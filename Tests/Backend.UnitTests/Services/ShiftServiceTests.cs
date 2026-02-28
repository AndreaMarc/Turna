using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Shifts;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Turna.Backend.UnitTests.Services;

public class ShiftServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ShiftService> _logger;
    private readonly ShiftService _shiftService;

    public ShiftServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _logger = new Mock<ILogger<ShiftService>>().Object;
        _shiftService = new ShiftService(_context, _logger);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region GetShiftsAsync Tests

    [Fact]
    public async Task GetShiftsAsync_ShouldReturnPagedResults()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);
        var employee = CreateTestUser("employee@test.com", UserRole.Employee);

        var shift = new Shift
        {
            SiteId = site.Id,
            EmployeeId = employee.Id,
            Role = "Cook",
            StartTime = DateTime.UtcNow.AddDays(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddHours(8),
            Status = ShiftStatus.Scheduled,
            CreatedBy = creator.Id,
            CreatedAt = DateTime.UtcNow
        };

        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync();

        var filter = new ShiftFilterDto { Page = 1, PageSize = 10 };

        // Act
        var result = await _shiftService.GetShiftsAsync(filter, creator.Id, UserRole.SuperAdmin);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Data.Should().HaveCount(1);
        result.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetShiftsAsync_EmployeeShouldOnlySeeOwnShifts()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);
        var employee1 = CreateTestUser("emp1@test.com", UserRole.Employee);
        var employee2 = CreateTestUser("emp2@test.com", UserRole.Employee);

        var shift1 = CreateTestShift(site.Id, employee1.Id, creator.Id);
        var shift2 = CreateTestShift(site.Id, employee2.Id, creator.Id);

        _context.Shifts.AddRange(shift1, shift2);
        await _context.SaveChangesAsync();

        var filter = new ShiftFilterDto { Page = 1, PageSize = 10 };

        // Act
        var result = await _shiftService.GetShiftsAsync(filter, employee1.Id, UserRole.Employee);

        // Assert
        result.Data.Should().HaveCount(1);
        result.Data.First().EmployeeId.Should().Be(employee1.Id);
    }

    #endregion

    #region CreateShiftAsync Tests

    [Fact]
    public async Task CreateShiftAsync_ShouldCreateShift()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager, site.Id);
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);

        var dto = new CreateShiftDto
        {
            SiteId = site.Id,
            EmployeeId = employee.Id,
            Role = "Cook",
            StartTime = DateTime.UtcNow.AddDays(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddHours(8),
            Notes = "Test shift"
        };

        // Act
        var result = await _shiftService.CreateShiftAsync(dto, creator.Id);

        // Assert
        result.Should().NotBeNull();
        result.SiteId.Should().Be(site.Id);
        result.EmployeeId.Should().Be(employee.Id);
        result.Status.Should().Be("Scheduled");

        var savedShift = await _context.Shifts.FirstOrDefaultAsync(s => s.EmployeeId == employee.Id);
        savedShift.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateShiftAsync_ShouldThrowBusinessException_WhenEndTimeBeforeStartTime()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);

        var dto = new CreateShiftDto
        {
            SiteId = site.Id,
            Role = "Cook",
            StartTime = DateTime.UtcNow.AddDays(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddHours(-2) // Before start time
        };

        // Act & Assert
        await Assert.ThrowsAsync<BusinessException>(
            () => _shiftService.CreateShiftAsync(dto, creator.Id)
        );
    }

    [Fact]
    public async Task CreateShiftAsync_ShouldThrowNotFoundException_WhenSiteNotFound()
    {
        // Arrange
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);

        var dto = new CreateShiftDto
        {
            SiteId = 99999,
            Role = "Cook",
            StartTime = DateTime.UtcNow.AddDays(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddHours(8)
        };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _shiftService.CreateShiftAsync(dto, creator.Id)
        );
    }

    #endregion

    #region ClockInAsync Tests

    [Fact]
    public async Task ClockInAsync_ShouldUpdateShiftToInProgress()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);
        var employee = CreateTestUser("employee@test.com", UserRole.Employee);

        var shift = CreateTestShift(site.Id, employee.Id, creator.Id);
        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync();

        // Act
        var result = await _shiftService.ClockInAsync(shift.Id, employee.Id);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be("InProgress");
        result.ActualStartTime.Should().NotBeNull();

        var updatedShift = await _context.Shifts.FindAsync(shift.Id);
        updatedShift!.Status.Should().Be(ShiftStatus.InProgress);
        updatedShift.ActualStartTime.Should().NotBeNull();
    }

    [Fact]
    public async Task ClockInAsync_ShouldThrowUnauthorizedException_WhenWrongEmployee()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);
        var employee1 = CreateTestUser("emp1@test.com", UserRole.Employee);
        var employee2 = CreateTestUser("emp2@test.com", UserRole.Employee);

        var shift = CreateTestShift(site.Id, employee1.Id, creator.Id);
        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _shiftService.ClockInAsync(shift.Id, employee2.Id)
        );
    }

    [Fact]
    public async Task ClockInAsync_ShouldThrowBusinessException_WhenAlreadyClockedIn()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);
        var employee = CreateTestUser("employee@test.com", UserRole.Employee);

        var shift = CreateTestShift(site.Id, employee.Id, creator.Id);
        shift.ActualStartTime = DateTime.UtcNow;
        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<BusinessException>(
            () => _shiftService.ClockInAsync(shift.Id, employee.Id)
        );
    }

    #endregion

    #region ClockOutAsync Tests

    [Fact]
    public async Task ClockOutAsync_ShouldUpdateShiftToCompleted()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);
        var employee = CreateTestUser("employee@test.com", UserRole.Employee);

        var shift = CreateTestShift(site.Id, employee.Id, creator.Id);
        shift.Status = ShiftStatus.InProgress;
        shift.ActualStartTime = DateTime.UtcNow.AddHours(-4);
        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync();

        // Act
        var result = await _shiftService.ClockOutAsync(shift.Id, employee.Id);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be("Completed");
        result.ActualEndTime.Should().NotBeNull();

        var updatedShift = await _context.Shifts.FindAsync(shift.Id);
        updatedShift!.Status.Should().Be(ShiftStatus.Completed);
        updatedShift.ActualEndTime.Should().NotBeNull();
    }

    [Fact]
    public async Task ClockOutAsync_ShouldThrowBusinessException_WhenNotClockedIn()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);
        var employee = CreateTestUser("employee@test.com", UserRole.Employee);

        var shift = CreateTestShift(site.Id, employee.Id, creator.Id);
        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<BusinessException>(
            () => _shiftService.ClockOutAsync(shift.Id, employee.Id)
        );
    }

    #endregion

    #region UpdateShiftAsync Tests

    [Fact]
    public async Task UpdateShiftAsync_ShouldUpdateShift()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);
        var employee = CreateTestUser("employee@test.com", UserRole.Employee);

        var shift = CreateTestShift(site.Id, employee.Id, creator.Id);
        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync();

        var dto = new UpdateShiftDto
        {
            Role = "Updated Role",
            Notes = "Updated notes"
        };

        // Act
        var result = await _shiftService.UpdateShiftAsync(shift.Id, dto, creator.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Role.Should().Be("Updated Role");
        result.Notes.Should().Be("Updated notes");
    }

    [Fact]
    public async Task UpdateShiftAsync_ShouldReturnNull_WhenShiftNotExists()
    {
        // Arrange
        var dto = new UpdateShiftDto { Role = "Test" };

        // Act
        var result = await _shiftService.UpdateShiftAsync(99999, dto, 1);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region DeleteShiftAsync Tests

    [Fact]
    public async Task DeleteShiftAsync_ShouldCancelShift()
    {
        // Arrange
        var site = CreateTestSite();
        var creator = CreateTestUser("creator@test.com", UserRole.Manager);
        var employee = CreateTestUser("employee@test.com", UserRole.Employee);

        var shift = CreateTestShift(site.Id, employee.Id, creator.Id);
        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync();

        // Act
        var result = await _shiftService.DeleteShiftAsync(shift.Id, creator.Id);

        // Assert
        result.Should().BeTrue();

        var cancelledShift = await _context.Shifts.FindAsync(shift.Id);
        cancelledShift!.Status.Should().Be(ShiftStatus.Cancelled);
    }

    [Fact]
    public async Task DeleteShiftAsync_ShouldReturnFalse_WhenShiftNotExists()
    {
        // Act
        var result = await _shiftService.DeleteShiftAsync(99999, 1);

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

    private User CreateTestUser(string email, UserRole role, int? siteId = null)
    {
        var user = new User
        {
            Email = email,
            PasswordHash = "hash",
            FirstName = "Test",
            LastName = "User",
            Role = role,
            SiteId = siteId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        _context.SaveChanges();
        return user;
    }

    private Shift CreateTestShift(int siteId, int? employeeId, int createdBy)
    {
        return new Shift
        {
            SiteId = siteId,
            EmployeeId = employeeId,
            Role = "Cook",
            StartTime = DateTime.UtcNow.AddDays(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddHours(8),
            Status = ShiftStatus.Scheduled,
            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow
        };
    }

    #endregion
}
