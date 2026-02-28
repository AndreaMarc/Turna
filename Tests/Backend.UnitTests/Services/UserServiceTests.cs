using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Users;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Turna.Backend.UnitTests.Services;

public class UserServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UserService> _logger;
    private readonly UserService _userService;

    public UserServiceTests()
    {
        // Setup in-memory database
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _logger = new Mock<ILogger<UserService>>().Object;
        _userService = new UserService(_context, _logger);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region GetUsersAsync Tests

    [Fact]
    public async Task GetUsersAsync_ShouldReturnPagedResults()
    {
        // Arrange
        var users = new List<User>
        {
            new User
            {
                Email = "user1@test.com",
                PasswordHash = "hash",
                FirstName = "Alice",
                LastName = "Smith",
                Role = UserRole.Employee,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new User
            {
                Email = "user2@test.com",
                PasswordHash = "hash",
                FirstName = "Bob",
                LastName = "Johnson",
                Role = UserRole.Employee,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            }
        };

        _context.Users.AddRange(users);
        await _context.SaveChangesAsync();

        var filter = new UserFilterDto { Page = 1, PageSize = 10 };

        // Act
        var result = await _userService.GetUsersAsync(filter, 1, UserRole.SuperAdmin);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Data.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
        result.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task GetUsersAsync_ShouldFilterByRole()
    {
        // Arrange
        var users = new List<User>
        {
            new User { Email = "manager@test.com", PasswordHash = "hash", FirstName = "Manager", LastName = "User", Role = UserRole.Manager, IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { Email = "employee@test.com", PasswordHash = "hash", FirstName = "Employee", LastName = "User", Role = UserRole.Employee, IsActive = true, CreatedAt = DateTime.UtcNow }
        };

        _context.Users.AddRange(users);
        await _context.SaveChangesAsync();

        var filter = new UserFilterDto { Role = UserRole.Manager, Page = 1, PageSize = 10 };

        // Act
        var result = await _userService.GetUsersAsync(filter, 1, UserRole.SuperAdmin);

        // Assert
        result.Data.Should().HaveCount(1);
        result.Data.First().Role.Should().Be(UserRole.Manager);
    }

    [Fact]
    public async Task GetUsersAsync_ShouldFilterBySearch()
    {
        // Arrange
        var users = new List<User>
        {
            new User { Email = "alice@test.com", PasswordHash = "hash", FirstName = "Alice", LastName = "Smith", Role = UserRole.Employee, IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { Email = "bob@test.com", PasswordHash = "hash", FirstName = "Bob", LastName = "Johnson", Role = UserRole.Employee, IsActive = true, CreatedAt = DateTime.UtcNow }
        };

        _context.Users.AddRange(users);
        await _context.SaveChangesAsync();

        var filter = new UserFilterDto { Search = "alice", Page = 1, PageSize = 10 };

        // Act
        var result = await _userService.GetUsersAsync(filter, 1, UserRole.SuperAdmin);

        // Assert
        result.Data.Should().HaveCount(1);
        result.Data.First().FirstName.Should().Be("Alice");
    }

    [Fact]
    public async Task GetUsersAsync_ManagerShouldOnlySeeSamesite()
    {
        // Arrange
        var manager = new User { Email = "manager@test.com", PasswordHash = "hash", FirstName = "Manager", LastName = "User", Role = UserRole.Manager, SiteId = 1, IsActive = true, CreatedAt = DateTime.UtcNow };
        var employee1 = new User { Email = "emp1@test.com", PasswordHash = "hash", FirstName = "Emp1", LastName = "User", Role = UserRole.Employee, SiteId = 1, IsActive = true, CreatedAt = DateTime.UtcNow };
        var employee2 = new User { Email = "emp2@test.com", PasswordHash = "hash", FirstName = "Emp2", LastName = "User", Role = UserRole.Employee, SiteId = 2, IsActive = true, CreatedAt = DateTime.UtcNow };

        _context.Users.AddRange(manager, employee1, employee2);
        await _context.SaveChangesAsync();

        var filter = new UserFilterDto { Page = 1, PageSize = 10 };

        // Act
        var result = await _userService.GetUsersAsync(filter, manager.Id, UserRole.Manager);

        // Assert
        result.Data.Should().HaveCount(2); // Manager + Emp1
        result.Data.Should().OnlyContain(u => u.SiteId == 1 || u.Id == manager.Id);
    }

    #endregion

    #region GetUserByIdAsync Tests

    [Fact]
    public async Task GetUserByIdAsync_ShouldReturnUser_WhenExists()
    {
        // Arrange
        var user = new User
        {
            Email = "user@test.com",
            PasswordHash = "hash",
            FirstName = "Test",
            LastName = "User",
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _userService.GetUserByIdAsync(user.Id, 1, UserRole.SuperAdmin);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be("user@test.com");
        result.FirstName.Should().Be("Test");
    }

    [Fact]
    public async Task GetUserByIdAsync_ShouldReturnNull_WhenNotExists()
    {
        // Act
        var result = await _userService.GetUserByIdAsync(99999, 1, UserRole.SuperAdmin);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetUserByIdAsync_ManagerShouldThrow_WhenDifferentSite()
    {
        // Arrange
        var manager = new User { Email = "manager@test.com", PasswordHash = "hash", FirstName = "Manager", LastName = "User", Role = UserRole.Manager, SiteId = 1, IsActive = true, CreatedAt = DateTime.UtcNow };
        var employee = new User { Email = "emp@test.com", PasswordHash = "hash", FirstName = "Emp", LastName = "User", Role = UserRole.Employee, SiteId = 2, IsActive = true, CreatedAt = DateTime.UtcNow };

        _context.Users.AddRange(manager, employee);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _userService.GetUserByIdAsync(employee.Id, manager.Id, UserRole.Manager)
        );
    }

    #endregion

    #region CreateUserAsync Tests

    [Fact]
    public async Task CreateUserAsync_ShouldCreateUser()
    {
        // Arrange
        var site = new Site
        {
            Name = "Test Site",
            Address = "123 Test St",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Sites.Add(site);
        await _context.SaveChangesAsync();

        var dto = new CreateUserDto
        {
            Email = "newuser@test.com",
            Password = "Password123!",
            FirstName = "New",
            LastName = "User",
            Role = UserRole.Employee,
            SiteId = site.Id
        };

        // Act
        var result = await _userService.CreateUserAsync(dto, 1);

        // Assert
        result.Should().NotBeNull();
        result.Email.Should().Be("newuser@test.com");
        result.FirstName.Should().Be("New");

        var savedUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        savedUser.Should().NotBeNull();
        savedUser!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task CreateUserAsync_ShouldHashPassword()
    {
        // Arrange
        var site = new Site
        {
            Name = "Test Site",
            Address = "123 Test St",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Sites.Add(site);
        await _context.SaveChangesAsync();

        var dto = new CreateUserDto
        {
            Email = "hashtest@test.com",
            Password = "PlainPassword123!",
            FirstName = "Hash",
            LastName = "Test",
            Role = UserRole.Employee,
            SiteId = site.Id
        };

        // Act
        await _userService.CreateUserAsync(dto, 1);

        // Assert
        var savedUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        savedUser!.PasswordHash.Should().NotBe(dto.Password);
        savedUser.PasswordHash.Should().StartWith("$2a$");
        BCrypt.Net.BCrypt.Verify(dto.Password, savedUser.PasswordHash).Should().BeTrue();
    }

    [Fact]
    public async Task CreateUserAsync_ShouldThrowConflictException_WhenEmailExists()
    {
        // Arrange
        var existingUser = new User
        {
            Email = "existing@test.com",
            PasswordHash = "hash",
            FirstName = "Existing",
            LastName = "User",
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(existingUser);
        await _context.SaveChangesAsync();

        var dto = new CreateUserDto
        {
            Email = "existing@test.com",
            Password = "Password123!",
            FirstName = "New",
            LastName = "User",
            Role = UserRole.Employee
        };

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(
            () => _userService.CreateUserAsync(dto, 1)
        );
    }

    [Fact]
    public async Task CreateUserAsync_ShouldThrowNotFoundException_WhenInvalidCompanyId()
    {
        // Arrange
        var site = CreateTestSite();
        var dto = new CreateUserDto
        {
            Email = "newuser@test.com",
            Password = "Password123!",
            FirstName = "New",
            LastName = "User",
            Role = UserRole.Manager,
            CompanyId = 99999,
            SiteId = site.Id
        };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _userService.CreateUserAsync(dto, 1)
        );
    }

    [Fact]
    public async Task CreateUserAsync_ShouldThrowNotFoundException_WhenInvalidSiteId()
    {
        // Arrange
        var dto = new CreateUserDto
        {
            Email = "newuser@test.com",
            Password = "Password123!",
            FirstName = "New",
            LastName = "User",
            Role = UserRole.Employee,
            SiteId = 99999
        };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _userService.CreateUserAsync(dto, 1)
        );
    }

    #endregion

    #region UpdateUserAsync Tests

    [Fact]
    public async Task UpdateUserAsync_ShouldUpdateUser()
    {
        // Arrange
        var user = new User
        {
            Email = "user@test.com",
            PasswordHash = "hash",
            FirstName = "Old",
            LastName = "Name",
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var dto = new UpdateUserDto
        {
            FirstName = "New",
            LastName = "UpdatedName"
        };

        // Act
        var result = await _userService.UpdateUserAsync(user.Id, dto, 1);

        // Assert
        result.Should().NotBeNull();
        result!.FirstName.Should().Be("New");
        result.LastName.Should().Be("UpdatedName");

        var updatedUser = await _context.Users.FindAsync(user.Id);
        updatedUser!.FirstName.Should().Be("New");
        updatedUser.LastName.Should().Be("UpdatedName");
    }

    [Fact]
    public async Task UpdateUserAsync_ShouldReturnNull_WhenUserNotExists()
    {
        // Arrange
        var dto = new UpdateUserDto { FirstName = "Test" };

        // Act
        var result = await _userService.UpdateUserAsync(99999, dto, 1);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateUserAsync_ShouldThrowConflictException_WhenEmailAlreadyExists()
    {
        // Arrange
        var user1 = new User { Email = "user1@test.com", PasswordHash = "hash", FirstName = "User", LastName = "One", Role = UserRole.Employee, IsActive = true, CreatedAt = DateTime.UtcNow };
        var user2 = new User { Email = "user2@test.com", PasswordHash = "hash", FirstName = "User", LastName = "Two", Role = UserRole.Employee, IsActive = true, CreatedAt = DateTime.UtcNow };

        _context.Users.AddRange(user1, user2);
        await _context.SaveChangesAsync();

        var dto = new UpdateUserDto { Email = "user2@test.com" };

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(
            () => _userService.UpdateUserAsync(user1.Id, dto, 1)
        );
    }

    #endregion

    #region DeactivateUserAsync Tests

    [Fact]
    public async Task DeactivateUserAsync_ShouldDeactivateUser()
    {
        // Arrange
        var user = new User
        {
            Email = "user@test.com",
            PasswordHash = "hash",
            FirstName = "Test",
            LastName = "User",
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _userService.DeactivateUserAsync(user.Id, 1);

        // Assert
        result.Should().BeTrue();

        var deactivatedUser = await _context.Users.FindAsync(user.Id);
        deactivatedUser!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task DeactivateUserAsync_ShouldReturnFalse_WhenUserNotExists()
    {
        // Act
        var result = await _userService.DeactivateUserAsync(99999, 1);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Helper Methods

    private Site CreateTestSite()
    {
        var site = new Site
        {
            Name = "Test Site",
            Address = "123 Test St",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Sites.Add(site);
        _context.SaveChanges();
        return site;
    }

    #endregion
}
