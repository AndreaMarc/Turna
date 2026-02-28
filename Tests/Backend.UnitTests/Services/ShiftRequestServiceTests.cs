using Turna.Backend.Configuration;
using Turna.Backend.DTOs.ShiftRequests;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Turna.Backend.UnitTests.Services;

public class ShiftRequestServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ShiftRequestService> _logger;
    private readonly ShiftRequestService _shiftRequestService;

    public ShiftRequestServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _logger = new Mock<ILogger<ShiftRequestService>>().Object;
        _shiftRequestService = new ShiftRequestService(_context, _logger);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region GetShiftRequestsAsync Tests

    [Fact(Skip = "In-memory database doesn't handle navigation property Employee.Site")]
    public async Task GetShiftRequestsAsync_ShouldReturnPagedResults()
    {
        // Arrange
        var company = new Company { Name = "Test Company", IsActive = true, CreatedAt = DateTime.UtcNow };
        _context.Companies.Add(company);
        await _context.SaveChangesAsync();

        var site = new Site { Name = "Test Site", Address = "123 Test St", CompanyId = company.Id, IsActive = true, CreatedAt = DateTime.UtcNow };
        _context.Sites.Add(site);
        await _context.SaveChangesAsync();

        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);

        var shiftRequest = new ShiftRequest
        {
            EmployeeId = employee.Id,
            Type = RequestType.Leave,
            Status = RequestStatus.Pending,
            RequestedDateStart = DateTime.UtcNow.AddDays(1),
            RequestedDateEnd = DateTime.UtcNow.AddDays(5),
            Reason = "Vacation",
            CreatedAt = DateTime.UtcNow
        };

        _context.ShiftRequests.Add(shiftRequest);
        await _context.SaveChangesAsync();

        var filter = new ShiftRequestFilterDto { Page = 1, PageSize = 10 };

        // Act
        var result = await _shiftRequestService.GetShiftRequestsAsync(filter, employee.Id, UserRole.SuperAdmin);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Data.Should().HaveCount(1);
        result.TotalCount.Should().Be(1);
    }

    [Fact(Skip = "In-memory database doesn't handle navigation property Employee.Site")]
    public async Task GetShiftRequestsAsync_EmployeeShouldOnlySeeOwnRequests()
    {
        // Arrange
        var company = new Company { Name = "Test Company", IsActive = true, CreatedAt = DateTime.UtcNow };
        _context.Companies.Add(company);
        await _context.SaveChangesAsync();

        var site = new Site { Name = "Test Site", Address = "123 Test St", CompanyId = company.Id, IsActive = true, CreatedAt = DateTime.UtcNow };
        _context.Sites.Add(site);
        await _context.SaveChangesAsync();

        var employee1 = CreateTestUser("emp1@test.com", UserRole.Employee, site.Id);
        var employee2 = CreateTestUser("emp2@test.com", UserRole.Employee, site.Id);

        var request1 = CreateTestShiftRequest(employee1.Id);
        var request2 = CreateTestShiftRequest(employee2.Id);

        _context.ShiftRequests.AddRange(request1, request2);
        await _context.SaveChangesAsync();

        var filter = new ShiftRequestFilterDto { Page = 1, PageSize = 10 };

        // Act
        var result = await _shiftRequestService.GetShiftRequestsAsync(filter, employee1.Id, UserRole.Employee);

        // Assert
        result.Data.Should().HaveCount(1);
        result.Data.First().EmployeeId.Should().Be(employee1.Id);
    }

    #endregion

    #region GetShiftRequestByIdAsync Tests

    [Fact]
    public async Task GetShiftRequestByIdAsync_ShouldReturnRequest_WhenExists()
    {
        // Arrange
        var site = CreateTestSite();
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);
        var request = CreateTestShiftRequest(employee.Id);

        _context.ShiftRequests.Add(request);
        await _context.SaveChangesAsync();

        // Act
        var result = await _shiftRequestService.GetShiftRequestByIdAsync(request.Id, employee.Id, UserRole.Employee);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(request.Id);
        result.Type.Should().Be("Leave");
    }

    [Fact]
    public async Task GetShiftRequestByIdAsync_ShouldReturnNull_WhenNotExists()
    {
        // Act
        var result = await _shiftRequestService.GetShiftRequestByIdAsync(99999, 1, UserRole.SuperAdmin);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetShiftRequestByIdAsync_EmployeeShouldThrow_WhenDifferentEmployee()
    {
        // Arrange
        var site = CreateTestSite();
        var employee1 = CreateTestUser("emp1@test.com", UserRole.Employee, site.Id);
        var employee2 = CreateTestUser("emp2@test.com", UserRole.Employee, site.Id);
        var request = CreateTestShiftRequest(employee1.Id);

        _context.ShiftRequests.Add(request);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _shiftRequestService.GetShiftRequestByIdAsync(request.Id, employee2.Id, UserRole.Employee)
        );
    }

    #endregion

    #region CreateShiftRequestAsync Tests

    [Fact]
    public async Task CreateShiftRequestAsync_ShouldCreateLeaveRequest()
    {
        // Arrange
        var site = CreateTestSite();
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);

        var dto = new CreateShiftRequestDto
        {
            Type = RequestType.Leave,
            RequestedDateStart = DateTime.UtcNow.AddDays(1),
            RequestedDateEnd = DateTime.UtcNow.AddDays(5),
            Reason = "Vacation"
        };

        // Act
        var result = await _shiftRequestService.CreateShiftRequestAsync(dto, employee.Id);

        // Assert
        result.Should().NotBeNull();
        result.Type.Should().Be("Leave");
        result.Status.Should().Be("Pending");

        var savedRequest = await _context.ShiftRequests.FirstOrDefaultAsync(r => r.EmployeeId == employee.Id);
        savedRequest.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateShiftRequestAsync_ShouldThrowBusinessException_WhenLeaveWithoutEndDate()
    {
        // Arrange
        var site = CreateTestSite();
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);

        var dto = new CreateShiftRequestDto
        {
            Type = RequestType.Leave,
            RequestedDateStart = DateTime.UtcNow.AddDays(1),
            Reason = "Vacation"
            // No RequestedDateEnd
        };

        // Act & Assert
        await Assert.ThrowsAsync<BusinessException>(
            () => _shiftRequestService.CreateShiftRequestAsync(dto, employee.Id)
        );
    }

    [Fact]
    public async Task CreateShiftRequestAsync_ShouldThrowBusinessException_WhenSwapShiftWithoutShiftId()
    {
        // Arrange
        var site = CreateTestSite();
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);

        var dto = new CreateShiftRequestDto
        {
            Type = RequestType.SwapShift,
            RequestedDateStart = DateTime.UtcNow.AddDays(1),
            Reason = "Need to swap"
            // No ShiftId
        };

        // Act & Assert
        await Assert.ThrowsAsync<BusinessException>(
            () => _shiftRequestService.CreateShiftRequestAsync(dto, employee.Id)
        );
    }

    [Fact]
    public async Task CreateShiftRequestAsync_ShouldCreateSwapShiftRequest()
    {
        // Arrange
        var site = CreateTestSite();
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);
        var creator = CreateTestUser("creator@test.com", UserRole.Manager, site.Id);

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

        var dto = new CreateShiftRequestDto
        {
            Type = RequestType.SwapShift,
            ShiftId = shift.Id,
            RequestedDateStart = DateTime.UtcNow.AddDays(1),
            Reason = "Need to swap shift"
        };

        // Act
        var result = await _shiftRequestService.CreateShiftRequestAsync(dto, employee.Id);

        // Assert
        result.Should().NotBeNull();
        result.Type.Should().Be("SwapShift");
        result.ShiftId.Should().Be(shift.Id);
    }

    #endregion

    #region ReviewShiftRequestAsync Tests

    [Fact]
    public async Task ReviewShiftRequestAsync_ShouldApproveRequest()
    {
        // Arrange
        var site = CreateTestSite();
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);
        var manager = CreateTestUser("manager@test.com", UserRole.Manager, site.Id);
        var request = CreateTestShiftRequest(employee.Id);

        _context.ShiftRequests.Add(request);
        await _context.SaveChangesAsync();

        var dto = new ReviewShiftRequestDto
        {
            Approved = true
        };

        // Act
        var result = await _shiftRequestService.ReviewShiftRequestAsync(request.Id, dto, manager.Id);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be("Approved");
        result.ApprovedBy.Should().Be(manager.Id);

        var updatedRequest = await _context.ShiftRequests.FindAsync(request.Id);
        updatedRequest!.Status.Should().Be(RequestStatus.Approved);
    }

    [Fact]
    public async Task ReviewShiftRequestAsync_ShouldRejectRequest()
    {
        // Arrange
        var site = CreateTestSite();
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);
        var manager = CreateTestUser("manager@test.com", UserRole.Manager, site.Id);
        var request = CreateTestShiftRequest(employee.Id);

        _context.ShiftRequests.Add(request);
        await _context.SaveChangesAsync();

        var dto = new ReviewShiftRequestDto
        {
            Approved = false,
            RejectionReason = "Not enough staff coverage"
        };

        // Act
        var result = await _shiftRequestService.ReviewShiftRequestAsync(request.Id, dto, manager.Id);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be("Rejected");
        result.RejectionReason.Should().Be("Not enough staff coverage");
    }

    [Fact]
    public async Task ReviewShiftRequestAsync_ShouldThrowNotFoundException_WhenRequestNotExists()
    {
        // Arrange
        var dto = new ReviewShiftRequestDto { Approved = true };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _shiftRequestService.ReviewShiftRequestAsync(99999, dto, 1)
        );
    }

    [Fact]
    public async Task ReviewShiftRequestAsync_ShouldThrowBusinessException_WhenAlreadyProcessed()
    {
        // Arrange
        var site = CreateTestSite();
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);
        var manager = CreateTestUser("manager@test.com", UserRole.Manager, site.Id);
        var request = CreateTestShiftRequest(employee.Id);
        request.Status = RequestStatus.Approved;

        _context.ShiftRequests.Add(request);
        await _context.SaveChangesAsync();

        var dto = new ReviewShiftRequestDto { Approved = false };

        // Act & Assert
        await Assert.ThrowsAsync<BusinessException>(
            () => _shiftRequestService.ReviewShiftRequestAsync(request.Id, dto, manager.Id)
        );
    }

    #endregion

    #region CancelShiftRequestAsync Tests

    [Fact]
    public async Task CancelShiftRequestAsync_ShouldCancelRequest()
    {
        // Arrange
        var site = CreateTestSite();
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);
        var request = CreateTestShiftRequest(employee.Id);

        _context.ShiftRequests.Add(request);
        await _context.SaveChangesAsync();

        // Act
        var result = await _shiftRequestService.CancelShiftRequestAsync(request.Id, employee.Id);

        // Assert
        result.Should().BeTrue();

        var cancelledRequest = await _context.ShiftRequests.FindAsync(request.Id);
        cancelledRequest!.Status.Should().Be(RequestStatus.Cancelled);
    }

    [Fact]
    public async Task CancelShiftRequestAsync_ShouldReturnFalse_WhenRequestNotExists()
    {
        // Act
        var result = await _shiftRequestService.CancelShiftRequestAsync(99999, 1);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task CancelShiftRequestAsync_ShouldThrowUnauthorizedException_WhenDifferentEmployee()
    {
        // Arrange
        var site = CreateTestSite();
        var employee1 = CreateTestUser("emp1@test.com", UserRole.Employee, site.Id);
        var employee2 = CreateTestUser("emp2@test.com", UserRole.Employee, site.Id);
        var request = CreateTestShiftRequest(employee1.Id);

        _context.ShiftRequests.Add(request);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _shiftRequestService.CancelShiftRequestAsync(request.Id, employee2.Id)
        );
    }

    [Fact]
    public async Task CancelShiftRequestAsync_ShouldThrowBusinessException_WhenNotPending()
    {
        // Arrange
        var site = CreateTestSite();
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, site.Id);
        var request = CreateTestShiftRequest(employee.Id);
        request.Status = RequestStatus.Approved;

        _context.ShiftRequests.Add(request);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<BusinessException>(
            () => _shiftRequestService.CancelShiftRequestAsync(request.Id, employee.Id)
        );
    }

    #endregion

    #region Helper Methods

    private Site CreateTestSite()
    {
        var company = new Company
        {
            Name = "Test Company",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Companies.Add(company);
        _context.SaveChanges();

        var site = new Site
        {
            Name = "Test Site",
            Address = "123 Test St",
            CompanyId = company.Id,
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

    private ShiftRequest CreateTestShiftRequest(int employeeId)
    {
        return new ShiftRequest
        {
            EmployeeId = employeeId,
            Type = RequestType.Leave,
            Status = RequestStatus.Pending,
            RequestedDateStart = DateTime.UtcNow.AddDays(1),
            RequestedDateEnd = DateTime.UtcNow.AddDays(5),
            Reason = "Test reason",
            CreatedAt = DateTime.UtcNow
        };
    }

    #endregion
}
