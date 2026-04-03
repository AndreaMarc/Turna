using Microsoft.EntityFrameworkCore;
using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Companies;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;

namespace Turna.Backend.Services;

public interface ICompanyService
{
    Task<PagedResponse<CompanyDto>> GetCompaniesAsync(CompanyFilterDto filter);
    Task<CompanyDto?> GetCompanyByIdAsync(int id);
    Task<CompanyDto> CreateCompanyWithOwnerAsync(CreateCompanyDto dto);
    Task<CompanyDto?> UpdateCompanyAsync(int id, UpdateCompanyDto dto, int currentUserId, UserRole currentUserRole);
    Task<bool> DeactivateCompanyAsync(int id);
}

public class CompanyService : ICompanyService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CompanyService> _logger;

    public CompanyService(ApplicationDbContext context, ILogger<CompanyService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PagedResponse<CompanyDto>> GetCompaniesAsync(CompanyFilterDto filter)
    {
        var query = _context.Companies
            .Include(c => c.Owner)
            .AsQueryable();

        if (!string.IsNullOrEmpty(filter.Search))
        {
            var search = filter.Search.ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(search)
                || (c.City != null && c.City.ToLower().Contains(search))
                || c.Owner.Email.ToLower().Contains(search));
        }

        if (filter.IsActive.HasValue)
            query = query.Where(c => c.IsActive == filter.IsActive.Value);

        if (filter.Type.HasValue)
            query = query.Where(c => c.Type == filter.Type.Value);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);

        var companies = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(c => new CompanyDto
            {
                Id = c.Id,
                Name = c.Name,
                Type = c.Type.ToString(),
                OwnerId = c.OwnerId,
                OwnerName = c.Owner.FullName,
                OwnerEmail = c.Owner.Email,
                VatNumber = c.VatNumber,
                Address = c.Address,
                City = c.City,
                Country = c.Country,
                SubscriptionPlan = c.SubscriptionPlan.ToString(),
                SubscriptionExpiresAt = c.SubscriptionExpiresAt,
                TenantCode = c.TenantCode,
                LoyaltyEnabled = c.LoyaltyEnabled,
                IsActive = c.IsActive,
                SiteCount = c.Sites.Count(s => s.IsActive),
                EmployeeCount = c.Employees.Count(e => e.IsActive),
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();

        return new PagedResponse<CompanyDto>
        {
            Success = true,
            Data = companies,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    public async Task<CompanyDto?> GetCompanyByIdAsync(int id)
    {
        var company = await _context.Companies
            .Include(c => c.Owner)
            .Include(c => c.Sites)
            .Include(c => c.Employees)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (company == null) return null;

        return new CompanyDto
        {
            Id = company.Id,
            Name = company.Name,
            Type = company.Type.ToString(),
            OwnerId = company.OwnerId,
            OwnerName = company.Owner.FullName,
            OwnerEmail = company.Owner.Email,
            VatNumber = company.VatNumber,
            Address = company.Address,
            City = company.City,
            Country = company.Country,
            SubscriptionPlan = company.SubscriptionPlan.ToString(),
            SubscriptionExpiresAt = company.SubscriptionExpiresAt,
            TenantCode = company.TenantCode,
            LoyaltyEnabled = company.LoyaltyEnabled,
            IsActive = company.IsActive,
            SiteCount = company.Sites.Count(s => s.IsActive),
            EmployeeCount = company.Employees.Count(e => e.IsActive),
            CreatedAt = company.CreatedAt
        };
    }

    public async Task<CompanyDto> CreateCompanyWithOwnerAsync(CreateCompanyDto dto)
    {
        // Validazioni
        if (await _context.Users.AnyAsync(u => u.Email == dto.OwnerEmail))
            throw new ConflictException($"L'email {dto.OwnerEmail} e' gia' in uso");

        if (!string.IsNullOrEmpty(dto.TenantCode))
        {
            if (await _context.Companies.AnyAsync(c => c.TenantCode == dto.TenantCode))
                throw new ConflictException($"Il codice tenant '{dto.TenantCode}' e' gia' in uso");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // 1. Crea Owner
        var owner = new User
        {
            Email = dto.OwnerEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.OwnerPassword),
            FirstName = dto.OwnerFirstName,
            LastName = dto.OwnerLastName,
            Role = UserRole.Owner,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Users.Add(owner);
        await _context.SaveChangesAsync();

        // 2. Crea Company
        var company = new Company
        {
            Name = dto.Name,
            Type = dto.Type,
            OwnerId = owner.Id,
            VatNumber = dto.VatNumber,
            Address = dto.Address,
            City = dto.City,
            Country = dto.Country,
            SubscriptionPlan = dto.SubscriptionPlan,
            TenantCode = dto.TenantCode,
            LoyaltyEnabled = dto.LoyaltyEnabled,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Companies.Add(company);
        await _context.SaveChangesAsync();

        // 3. Assegna CompanyId all'Owner
        owner.CompanyId = company.Id;
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        _logger.LogInformation("Company creata: {CompanyId} ({CompanyName}) con Owner {OwnerId}", company.Id, company.Name, owner.Id);

        return (await GetCompanyByIdAsync(company.Id))!;
    }

    public async Task<CompanyDto?> UpdateCompanyAsync(int id, UpdateCompanyDto dto, int currentUserId, UserRole currentUserRole)
    {
        var company = await _context.Companies.FindAsync(id);
        if (company == null) return null;

        // Owner puo' modificare solo la propria company e solo campi loyalty
        if (currentUserRole == UserRole.Owner)
        {
            var user = await _context.Users.FindAsync(currentUserId);
            if (user?.CompanyId != id)
                throw new UnauthorizedException("Puoi modificare solo la tua azienda");

            // Owner puo' modificare solo TenantCode e LoyaltyEnabled
            if (dto.TenantCode != null) company.TenantCode = dto.TenantCode;
            if (dto.LoyaltyEnabled.HasValue) company.LoyaltyEnabled = dto.LoyaltyEnabled.Value;
        }
        else
        {
            // SuperAdmin puo' modificare tutto
            if (dto.Name != null) company.Name = dto.Name;
            if (dto.Type.HasValue) company.Type = dto.Type.Value;
            if (dto.VatNumber != null) company.VatNumber = dto.VatNumber;
            if (dto.Address != null) company.Address = dto.Address;
            if (dto.City != null) company.City = dto.City;
            if (dto.SubscriptionPlan.HasValue) company.SubscriptionPlan = dto.SubscriptionPlan.Value;
            if (dto.TenantCode != null) company.TenantCode = dto.TenantCode;
            if (dto.LoyaltyEnabled.HasValue) company.LoyaltyEnabled = dto.LoyaltyEnabled.Value;
            if (dto.IsActive.HasValue) company.IsActive = dto.IsActive.Value;
        }

        // Validazione TenantCode unico
        if (dto.TenantCode != null && !string.IsNullOrEmpty(dto.TenantCode))
        {
            if (await _context.Companies.AnyAsync(c => c.TenantCode == dto.TenantCode && c.Id != id))
                throw new ConflictException($"Il codice tenant '{dto.TenantCode}' e' gia' in uso");
        }

        company.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return await GetCompanyByIdAsync(id);
    }

    public async Task<bool> DeactivateCompanyAsync(int id)
    {
        var company = await _context.Companies.FindAsync(id);
        if (company == null) return false;

        company.IsActive = false;
        company.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Company disattivata: {CompanyId}", id);
        return true;
    }
}
