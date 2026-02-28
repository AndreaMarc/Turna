using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Sites;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Turna.Backend.UnitTests.Services;

public class SiteServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SiteService> _logger;
    private readonly SiteService _siteService;

    public SiteServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _logger = new Mock<ILogger<SiteService>>().Object;
        _siteService = new SiteService(_context, _logger);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region GetSitesAsync Tests

    [Fact]
    public async Task GetSitesAsync_ShouldReturnPagedResults()
    {
        // Arrange
        var company = CreateTestCompany();
        var site1 = CreateTestSite(company.Id, "Site 1");
        var site2 = CreateTestSite(company.Id, "Site 2");

        var filter = new SiteFilterDto { Page = 1, PageSize = 10 };

        // Act
        var result = await _siteService.GetSitesAsync(filter, 1, UserRole.SuperAdmin);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Data.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task GetSitesAsync_ManagerShouldOnlySeeSameSite()
    {
        // Arrange
        var company = CreateTestCompany();
        var site1 = CreateTestSite(company.Id, "Site 1");
        var site2 = CreateTestSite(company.Id, "Site 2");
        var manager = CreateTestUser("manager@test.com", UserRole.Manager, company.Id, site1.Id);

        var filter = new SiteFilterDto { Page = 1, PageSize = 10 };

        // Act
        var result = await _siteService.GetSitesAsync(filter, manager.Id, UserRole.Manager);

        // Assert
        result.Should().NotBeNull();
        result.Data.Should().HaveCount(1);
        result.Data.First().Id.Should().Be(site1.Id);
    }

    [Fact]
    public async Task GetSitesAsync_OwnerShouldOnlySeeCompanySites()
    {
        // Arrange
        var company1 = CreateTestCompany("Company 1");
        var company2 = CreateTestCompany("Company 2");
        var site1 = CreateTestSite(company1.Id, "Site 1");
        var site2 = CreateTestSite(company2.Id, "Site 2");
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company1.Id);

        var filter = new SiteFilterDto { Page = 1, PageSize = 10 };

        // Act
        var result = await _siteService.GetSitesAsync(filter, owner.Id, UserRole.Owner);

        // Assert
        result.Should().NotBeNull();
        result.Data.Should().HaveCount(1);
        result.Data.First().CompanyId.Should().Be(company1.Id);
    }

    [Fact]
    public async Task GetSitesAsync_ShouldFilterByCompanyId()
    {
        // Arrange
        var company1 = CreateTestCompany("Company 1");
        var company2 = CreateTestCompany("Company 2");
        var site1 = CreateTestSite(company1.Id, "Site 1");
        var site2 = CreateTestSite(company2.Id, "Site 2");

        var filter = new SiteFilterDto { CompanyId = company1.Id, Page = 1, PageSize = 10 };

        // Act
        var result = await _siteService.GetSitesAsync(filter, 1, UserRole.SuperAdmin);

        // Assert
        result.Data.Should().HaveCount(1);
        result.Data.First().CompanyId.Should().Be(company1.Id);
    }

    [Fact]
    public async Task GetSitesAsync_ShouldFilterByIsActive()
    {
        // Arrange
        var company = CreateTestCompany();
        var activeSite = CreateTestSite(company.Id, "Active Site", true);
        var inactiveSite = CreateTestSite(company.Id, "Inactive Site", false);

        var filter = new SiteFilterDto { IsActive = true, Page = 1, PageSize = 10 };

        // Act
        var result = await _siteService.GetSitesAsync(filter, 1, UserRole.SuperAdmin);

        // Assert
        result.Data.Should().HaveCount(1);
        result.Data.First().Name.Should().Be("Active Site");
    }

    [Fact]
    public async Task GetSitesAsync_ShouldSearchByName()
    {
        // Arrange
        var company = CreateTestCompany();
        var site1 = CreateTestSite(company.Id, "Main Office");
        var site2 = CreateTestSite(company.Id, "Branch Office");

        var filter = new SiteFilterDto { Search = "Main", Page = 1, PageSize = 10 };

        // Act
        var result = await _siteService.GetSitesAsync(filter, 1, UserRole.SuperAdmin);

        // Assert
        result.Data.Should().HaveCount(1);
        result.Data.First().Name.Should().Contain("Main");
    }

    #endregion

    #region GetSiteByIdAsync Tests

    [Fact]
    public async Task GetSiteByIdAsync_ShouldReturnSite_WhenExists()
    {
        // Arrange
        var company = CreateTestCompany();
        var site = CreateTestSite(company.Id, "Test Site");

        // Act
        var result = await _siteService.GetSiteByIdAsync(site.Id, 1, UserRole.SuperAdmin);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(site.Id);
        result.Name.Should().Be("Test Site");
    }

    [Fact]
    public async Task GetSiteByIdAsync_ShouldReturnNull_WhenNotExists()
    {
        // Act
        var result = await _siteService.GetSiteByIdAsync(99999, 1, UserRole.SuperAdmin);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetSiteByIdAsync_ManagerShouldOnlyAccessSameSite()
    {
        // Arrange
        var company = CreateTestCompany();
        var site1 = CreateTestSite(company.Id, "Site 1");
        var site2 = CreateTestSite(company.Id, "Site 2");
        var manager = CreateTestUser("manager@test.com", UserRole.Manager, company.Id, site1.Id);

        // Act
        var result1 = await _siteService.GetSiteByIdAsync(site1.Id, manager.Id, UserRole.Manager);
        var result2 = await _siteService.GetSiteByIdAsync(site2.Id, manager.Id, UserRole.Manager);

        // Assert
        result1.Should().NotBeNull();
        result2.Should().BeNull();
    }

    #endregion

    #region CreateSiteAsync Tests

    [Fact]
    public async Task CreateSiteAsync_ShouldCreateSite()
    {
        // Arrange
        var company = CreateTestCompany();
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company.Id);

        var dto = new CreateSiteDto
        {
            CompanyId = company.Id,
            Name = "New Site",
            Address = "123 Main St",
            City = "Test City",
            PostalCode = "12345"
        };

        // Act
        var result = await _siteService.CreateSiteAsync(dto, owner.Id, UserRole.Owner);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("New Site");
        result.CompanyId.Should().Be(company.Id);

        var savedSite = await _context.Sites.FirstOrDefaultAsync(s => s.Name == "New Site");
        savedSite.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateSiteAsync_ShouldThrowUnauthorizedException_WhenInvalidCompanyId()
    {
        // Arrange
        var company = CreateTestCompany();
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company.Id);

        var dto = new CreateSiteDto
        {
            CompanyId = 99999,
            Name = "New Site",
            Address = "123 Main St",
            City = "Test City"
        };

        // Act & Assert - Owner trying to create site for different company
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _siteService.CreateSiteAsync(dto, owner.Id, UserRole.Owner)
        );
    }

    [Fact]
    public async Task CreateSiteAsync_OwnerCanOnlyCreateForOwnCompany()
    {
        // Arrange
        var company1 = CreateTestCompany("Company 1");
        var company2 = CreateTestCompany("Company 2");
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company1.Id);

        var dto = new CreateSiteDto
        {
            CompanyId = company2.Id,
            Name = "New Site",
            Address = "123 Main St",
            City = "Test City"
        };

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _siteService.CreateSiteAsync(dto, owner.Id, UserRole.Owner)
        );
    }

    [Fact]
    public async Task CreateSiteAsync_ShouldSetManagerId_WhenProvided()
    {
        // Arrange
        var company = CreateTestCompany();
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company.Id);
        var site = CreateTestSite(company.Id, "Temp Site");
        var manager = CreateTestUser("manager@test.com", UserRole.Manager, company.Id, site.Id);

        var dto = new CreateSiteDto
        {
            CompanyId = company.Id,
            Name = "New Site",
            Address = "123 Main St",
            City = "Test City",
            ManagerId = manager.Id
        };

        // Act
        var result = await _siteService.CreateSiteAsync(dto, owner.Id, UserRole.Owner);

        // Assert
        result.ManagerId.Should().Be(manager.Id);
        result.ManagerName.Should().Contain(manager.FirstName);
    }

    #endregion

    #region UpdateSiteAsync Tests

    [Fact]
    public async Task UpdateSiteAsync_ShouldUpdateSite()
    {
        // Arrange
        var company = CreateTestCompany();
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company.Id);
        var site = CreateTestSite(company.Id, "Old Name");

        var dto = new UpdateSiteDto
        {
            Name = "Updated Name",
            City = "Updated City"
        };

        // Act
        var result = await _siteService.UpdateSiteAsync(site.Id, dto, owner.Id, UserRole.Owner);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Updated Name");
        result.City.Should().Be("Updated City");

        var updatedSite = await _context.Sites.FindAsync(site.Id);
        updatedSite!.Name.Should().Be("Updated Name");
    }

    [Fact]
    public async Task UpdateSiteAsync_ShouldReturnNull_WhenSiteNotExists()
    {
        // Arrange
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, 1);
        var dto = new UpdateSiteDto { Name = "Updated Name" };

        // Act
        var result = await _siteService.UpdateSiteAsync(99999, dto, owner.Id, UserRole.Owner);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateSiteAsync_OwnerCanOnlyUpdateOwnCompanySites()
    {
        // Arrange
        var company1 = CreateTestCompany("Company 1");
        var company2 = CreateTestCompany("Company 2");
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company1.Id);
        var site = CreateTestSite(company2.Id, "Site");

        var dto = new UpdateSiteDto { Name = "Updated Name" };

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _siteService.UpdateSiteAsync(site.Id, dto, owner.Id, UserRole.Owner)
        );
    }

    [Fact]
    public async Task UpdateSiteAsync_ShouldUpdateManagerId()
    {
        // Arrange
        var company = CreateTestCompany();
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company.Id);
        var site = CreateTestSite(company.Id, "Site");
        var manager = CreateTestUser("manager@test.com", UserRole.Manager, company.Id, site.Id);

        var dto = new UpdateSiteDto
        {
            ManagerId = manager.Id
        };

        // Act
        var result = await _siteService.UpdateSiteAsync(site.Id, dto, owner.Id, UserRole.Owner);

        // Assert
        result!.ManagerId.Should().Be(manager.Id);
    }

    [Fact]
    public async Task UpdateSiteAsync_ShouldThrowBadRequestException_WhenInvalidManagerId()
    {
        // Arrange
        var company = CreateTestCompany();
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company.Id);
        var site = CreateTestSite(company.Id, "Site");

        var dto = new UpdateSiteDto
        {
            ManagerId = 99999
        };

        // Act & Assert - Invalid manager ID throws BadRequestException
        await Assert.ThrowsAsync<BadRequestException>(
            () => _siteService.UpdateSiteAsync(site.Id, dto, owner.Id, UserRole.Owner)
        );
    }

    [Fact]
    public async Task UpdateSiteAsync_ShouldThrowBadRequestException_WhenManagerNotManagerRole()
    {
        // Arrange
        var company = CreateTestCompany();
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company.Id);
        var site = CreateTestSite(company.Id, "Site");
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, company.Id, site.Id);

        var dto = new UpdateSiteDto
        {
            ManagerId = employee.Id
        };

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(
            () => _siteService.UpdateSiteAsync(site.Id, dto, owner.Id, UserRole.Owner)
        );
    }

    #endregion

    #region DeactivateSiteAsync Tests

    [Fact]
    public async Task DeactivateSiteAsync_ShouldDeactivateSite()
    {
        // Arrange
        var company = CreateTestCompany();
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company.Id);
        var site = CreateTestSite(company.Id, "Site", true);

        // Act
        var result = await _siteService.DeactivateSiteAsync(site.Id, owner.Id, UserRole.Owner);

        // Assert
        result.Should().BeTrue();

        var deactivatedSite = await _context.Sites.FindAsync(site.Id);
        deactivatedSite!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task DeactivateSiteAsync_ShouldReturnFalse_WhenSiteNotExists()
    {
        // Arrange
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, 1);

        // Act
        var result = await _siteService.DeactivateSiteAsync(99999, owner.Id, UserRole.Owner);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeactivateSiteAsync_ShouldThrowBadRequestException_WhenActiveEmployees()
    {
        // Arrange
        var company = CreateTestCompany();
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company.Id);
        var site = CreateTestSite(company.Id, "Site");
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, company.Id, site.Id);

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(
            () => _siteService.DeactivateSiteAsync(site.Id, owner.Id, UserRole.Owner)
        );
    }

    [Fact]
    public async Task DeactivateSiteAsync_ShouldThrowBadRequestException_WhenFutureShifts()
    {
        // Arrange
        var company = CreateTestCompany();
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company.Id);
        var site = CreateTestSite(company.Id, "Site");
        var employee = CreateTestUser("employee@test.com", UserRole.Employee, company.Id, site.Id);

        // Deactivate employee first
        employee.IsActive = false;
        await _context.SaveChangesAsync();

        // Create future shift
        var futureShift = new Shift
        {
            SiteId = site.Id,
            EmployeeId = employee.Id,
            Role = "Cook",
            StartTime = DateTime.UtcNow.AddDays(7),
            EndTime = DateTime.UtcNow.AddDays(7).AddHours(8),
            Status = ShiftStatus.Scheduled,
            CreatedBy = owner.Id,
            CreatedAt = DateTime.UtcNow
        };
        _context.Shifts.Add(futureShift);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(
            () => _siteService.DeactivateSiteAsync(site.Id, owner.Id, UserRole.Owner)
        );
    }

    [Fact]
    public async Task DeactivateSiteAsync_OwnerCanOnlyDeactivateOwnCompanySites()
    {
        // Arrange
        var company1 = CreateTestCompany("Company 1");
        var company2 = CreateTestCompany("Company 2");
        var owner = CreateTestUser("owner@test.com", UserRole.Owner, company1.Id);
        var site = CreateTestSite(company2.Id, "Site");

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _siteService.DeactivateSiteAsync(site.Id, owner.Id, UserRole.Owner)
        );
    }

    #endregion

    #region Helper Methods

    private Company CreateTestCompany(string name = "Test Company")
    {
        var company = new Company
        {
            Name = name,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Companies.Add(company);
        _context.SaveChanges();
        return company;
    }

    private Site CreateTestSite(int companyId, string name, bool isActive = true)
    {
        // Make sure the company exists and is tracked
        var company = _context.Companies.Find(companyId);
        if (company == null)
        {
            throw new InvalidOperationException($"Company with ID {companyId} not found. Create company first.");
        }

        var site = new Site
        {
            CompanyId = companyId,
            Company = company,  // Set navigation property explicitly
            Name = name,
            Address = "123 Test St",
            City = "Test City",
            PostalCode = "12345",
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };
        _context.Sites.Add(site);
        _context.SaveChanges();
        return site;
    }

    private User CreateTestUser(string email, UserRole role, int? companyId = null, int? siteId = null)
    {
        var user = new User
        {
            Email = email,
            PasswordHash = "hash",
            FirstName = "Test",
            LastName = "User",
            Role = role,
            CompanyId = companyId,
            SiteId = siteId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        _context.SaveChanges();
        return user;
    }

    #endregion
}
