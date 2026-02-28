using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Auth;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Turna.Backend.UnitTests.Services;

public class AuthServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        // Setup in-memory database
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);

        // Setup configuration with test JWT settings
        var inMemorySettings = new Dictionary<string, string>
        {
            {"Jwt:Key", "TestSecretKeyForJwtTokenGenerationThatIsLongEnough123456"},
            {"Jwt:Issuer", "TestIssuer"},
            {"Jwt:Audience", "TestAudience"},
            {"Jwt:ExpirationInMinutes", "1440"}
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings!)
            .Build();

        // Mock logger
        _logger = new Mock<ILogger<AuthService>>().Object;

        _authService = new AuthService(_context, _configuration, _logger);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorizedException_WhenUserNotExists()
    {
        // Arrange
        var request = new LoginRequest
        {
            Email = "nonexistent@test.com",
            Password = "password"
        };

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _authService.LoginAsync(request)
        );
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorizedException_WhenUserIsInactive()
    {
        // Arrange
        var user = new User
        {
            Email = "inactive@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password"),
            FirstName = "Inactive",
            LastName = "User",
            Role = UserRole.Employee,
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var request = new LoginRequest
        {
            Email = "inactive@test.com",
            Password = "password"
        };

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _authService.LoginAsync(request)
        );
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorizedException_WhenPasswordIsWrong()
    {
        // Arrange
        var user = new User
        {
            Email = "test@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("correctpassword"),
            FirstName = "Test",
            LastName = "User",
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var request = new LoginRequest
        {
            Email = "test@test.com",
            Password = "wrongpassword"
        };

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _authService.LoginAsync(request)
        );
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnLoginResponse_WhenCredentialsAreValid()
    {
        // Arrange
        var password = "TestPassword123!";
        var user = new User
        {
            Email = "valid@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            FirstName = "Valid",
            LastName = "User",
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var request = new LoginRequest
        {
            Email = "valid@test.com",
            Password = password
        };

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Token.Should().NotBeNullOrEmpty();
        result.User.Should().NotBeNull();
        result.User.Email.Should().Be("valid@test.com");
        result.User.FirstName.Should().Be("Valid");
        result.User.LastName.Should().Be("User");
        result.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task LoginAsync_ShouldUpdateLastLoginAt()
    {
        // Arrange
        var password = "TestPassword123!";
        var user = new User
        {
            Email = "login@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            FirstName = "Login",
            LastName = "Test",
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LastLoginAt = null
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var request = new LoginRequest
        {
            Email = "login@test.com",
            Password = password
        };

        // Act
        await _authService.LoginAsync(request);

        // Assert
        var updatedUser = await _context.Users.FindAsync(user.Id);
        updatedUser!.LastLoginAt.Should().NotBeNull();
        updatedUser.LastLoginAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task RegisterAsync_ShouldCreateNewUser()
    {
        // Arrange
        var request = new RegisterRequest
        {
            Email = "newuser@test.com",
            Password = "Password123!",
            FirstName = "New",
            LastName = "User",
            Role = UserRole.Employee,
            SiteId = 1
        };

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Token.Should().NotBeNullOrEmpty();
        result.User.Should().NotBeNull();
        result.User.Email.Should().Be(request.Email);
        result.User.FirstName.Should().Be(request.FirstName);
        result.User.LastName.Should().Be(request.LastName);

        // Verify user was saved
        var savedUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        savedUser.Should().NotBeNull();
        savedUser!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task RegisterAsync_ShouldHashPassword()
    {
        // Arrange
        var request = new RegisterRequest
        {
            Email = "hashtest@test.com",
            Password = "PlainPassword123!",
            FirstName = "Hash",
            LastName = "Test",
            Role = UserRole.Employee,
            SiteId = 1
        };

        // Act
        await _authService.RegisterAsync(request);

        // Assert
        var savedUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        savedUser.Should().NotBeNull();
        savedUser!.PasswordHash.Should().NotBe(request.Password);
        savedUser.PasswordHash.Should().StartWith("$2a$"); // BCrypt format

        // Verify password can be verified
        BCrypt.Net.BCrypt.Verify(request.Password, savedUser.PasswordHash).Should().BeTrue();
    }

    [Fact]
    public async Task RegisterAsync_ShouldThrowConflictException_WhenEmailAlreadyExists()
    {
        // Arrange
        var existingUser = new User
        {
            Email = "existing@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password"),
            FirstName = "Existing",
            LastName = "User",
            Role = UserRole.Employee,
            SiteId = 1,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(existingUser);
        await _context.SaveChangesAsync();

        var request = new RegisterRequest
        {
            Email = "existing@test.com",
            Password = "NewPassword123!",
            FirstName = "New",
            LastName = "User",
            Role = UserRole.Employee,
            SiteId = 1
        };

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(
            () => _authService.RegisterAsync(request)
        );
    }

    [Fact]
    public async Task GetCurrentUserAsync_ShouldReturnUser_WhenExists()
    {
        // Arrange
        var user = new User
        {
            Email = "current@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password"),
            FirstName = "Current",
            LastName = "User",
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _authService.GetCurrentUserAsync(user.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be("current@test.com");
        result.FirstName.Should().Be("Current");
    }

    [Fact]
    public async Task GetCurrentUserAsync_ShouldReturnNull_WhenUserNotExists()
    {
        // Act
        var result = await _authService.GetCurrentUserAsync(99999);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetCurrentUserAsync_ShouldReturnNull_WhenUserIsInactive()
    {
        // Arrange
        var user = new User
        {
            Email = "inactive@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password"),
            FirstName = "Inactive",
            LastName = "User",
            Role = UserRole.Employee,
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _authService.GetCurrentUserAsync(user.Id);

        // Assert
        result.Should().BeNull();
    }
}
