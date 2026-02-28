using Microsoft.EntityFrameworkCore;
using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Sites;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;

namespace Turna.Backend.Services;

public interface ISiteService
{
    Task<PagedResponse<SiteDto>> GetSitesAsync(SiteFilterDto filter, int currentUserId, UserRole currentUserRole);
    Task<SiteDto?> GetSiteByIdAsync(int id, int currentUserId, UserRole currentUserRole);
    Task<SiteDto> CreateSiteAsync(CreateSiteDto dto, int createdBy, UserRole currentUserRole);
    Task<SiteDto?> UpdateSiteAsync(int id, UpdateSiteDto dto, int currentUserId, UserRole currentUserRole);
    Task<bool> DeactivateSiteAsync(int id, int currentUserId, UserRole currentUserRole);
}

public class SiteService : ISiteService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SiteService> _logger;

    public SiteService(ApplicationDbContext context, ILogger<SiteService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PagedResponse<SiteDto>> GetSitesAsync(
        SiteFilterDto filter,
        int currentUserId,
        UserRole currentUserRole)
    {
        var query = _context.Sites
            .Include(s => s.Company)
            .Include(s => s.Manager)
            .Include(s => s.Employees)
            .AsQueryable();

        // Filtri basati su ruolo
        if (currentUserRole == UserRole.Manager)
        {
            var user = await _context.Users.FindAsync(currentUserId);
            if (user?.SiteId != null)
            {
                // Manager vede solo la propria sede
                query = query.Where(s => s.Id == user.SiteId);
            }
            else
            {
                // Manager senza sede non vede nulla
                return new PagedResponse<SiteDto>
                {
                    Success = true,
                    Data = new List<SiteDto>(),
                    Page = filter.Page,
                    PageSize = filter.PageSize,
                    TotalCount = 0,
                    TotalPages = 0,
                    Message = "Nessuna sede disponibile"
                };
            }
        }
        else if (currentUserRole == UserRole.Owner)
        {
            var user = await _context.Users.FindAsync(currentUserId);
            if (user?.CompanyId != null)
            {
                // Owner vede solo le sedi della sua azienda
                query = query.Where(s => s.CompanyId == user.CompanyId);
            }
        }
        // SuperAdmin vede tutto (nessun filtro)

        // Applica filtri aggiuntivi
        if (filter.CompanyId.HasValue)
            query = query.Where(s => s.CompanyId == filter.CompanyId.Value);

        if (filter.IsActive.HasValue)
            query = query.Where(s => s.IsActive == filter.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var searchLower = filter.Search.ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(searchLower) ||
                s.City.ToLower().Contains(searchLower) ||
                s.Address.ToLower().Contains(searchLower));
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);

        var sites = await query
            .OrderBy(s => s.Name)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(s => new SiteDto
            {
                Id = s.Id,
                CompanyId = s.CompanyId,
                CompanyName = s.Company.Name,
                Name = s.Name,
                Address = s.Address,
                City = s.City,
                PostalCode = s.PostalCode,
                PhoneNumber = s.PhoneNumber,
                ManagerId = s.ManagerId,
                ManagerName = s.Manager != null ? s.Manager.FullName : null,
                OpeningHours = s.OpeningHours,
                IsActive = s.IsActive,
                EmployeeCount = s.Employees.Count(e => e.IsActive),
                CreatedAt = s.CreatedAt
            })
            .ToListAsync();

        return new PagedResponse<SiteDto>
        {
            Success = true,
            Data = sites,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            Message = $"Trovate {totalCount} sedi"
        };
    }

    public async Task<SiteDto?> GetSiteByIdAsync(int id, int currentUserId, UserRole currentUserRole)
    {
        var site = await _context.Sites
            .Include(s => s.Company)
            .Include(s => s.Manager)
            .Include(s => s.Employees.Where(e => e.IsActive))
            .FirstOrDefaultAsync(s => s.Id == id);

        if (site == null)
            return null;

        // Verifica permessi
        if (currentUserRole == UserRole.Manager)
        {
            var currentUser = await _context.Users.FindAsync(currentUserId);
            if (currentUser?.SiteId != site.Id)
                throw new UnauthorizedException("Non puoi visualizzare sedi diverse dalla tua");
        }
        else if (currentUserRole == UserRole.Owner)
        {
            var currentUser = await _context.Users.FindAsync(currentUserId);
            if (currentUser?.CompanyId != site.CompanyId)
                throw new UnauthorizedException("Non puoi visualizzare sedi di altre aziende");
        }

        return new SiteDto
        {
            Id = site.Id,
            CompanyId = site.CompanyId,
            CompanyName = site.Company.Name,
            Name = site.Name,
            Address = site.Address,
            City = site.City,
            PostalCode = site.PostalCode,
            PhoneNumber = site.PhoneNumber,
            ManagerId = site.ManagerId,
            ManagerName = site.Manager?.FullName,
            OpeningHours = site.OpeningHours,
            IsActive = site.IsActive,
            EmployeeCount = site.Employees.Count,
            CreatedAt = site.CreatedAt
        };
    }

    public async Task<SiteDto> CreateSiteAsync(CreateSiteDto dto, int createdBy, UserRole currentUserRole)
    {
        // Validazione: Owner può creare sedi SOLO per la sua Company
        if (currentUserRole == UserRole.Owner)
        {
            var owner = await _context.Users.FindAsync(createdBy);
            if (owner?.CompanyId != dto.CompanyId)
            {
                throw new UnauthorizedException("Puoi creare sedi solo per la tua azienda");
            }
        }

        // Validazione: Verifica che la Company esista
        var company = await _context.Companies.FindAsync(dto.CompanyId);
        if (company == null)
        {
            throw new BadRequestException("Azienda non trovata");
        }

        // Validazione: Se viene assegnato un Manager, verifica che appartenga alla Company
        if (dto.ManagerId.HasValue)
        {
            var manager = await _context.Users.FindAsync(dto.ManagerId.Value);
            if (manager == null)
            {
                throw new BadRequestException("Manager non trovato");
            }
            if (manager.CompanyId != dto.CompanyId)
            {
                throw new BadRequestException("Il Manager deve appartenere alla stessa azienda della sede");
            }
            if (manager.Role != UserRole.Manager)
            {
                throw new BadRequestException("L'utente selezionato non ha il ruolo di Manager");
            }
        }

        // Crea la nuova sede
        var site = new Site
        {
            CompanyId = dto.CompanyId,
            Name = dto.Name,
            Address = dto.Address,
            City = dto.City,
            PostalCode = dto.PostalCode,
            PhoneNumber = dto.PhoneNumber,
            ManagerId = dto.ManagerId,
            OpeningHours = dto.OpeningHours,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Sites.Add(site);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Sede {SiteName} creata con successo da utente {UserId}", site.Name, createdBy);

        // Ricarica con le relazioni
        await _context.Entry(site).Reference(s => s.Company).LoadAsync();
        if (site.ManagerId.HasValue)
        {
            await _context.Entry(site).Reference(s => s.Manager).LoadAsync();
        }

        return new SiteDto
        {
            Id = site.Id,
            CompanyId = site.CompanyId,
            CompanyName = site.Company.Name,
            Name = site.Name,
            Address = site.Address,
            City = site.City,
            PostalCode = site.PostalCode,
            PhoneNumber = site.PhoneNumber,
            ManagerId = site.ManagerId,
            ManagerName = site.Manager?.FullName,
            OpeningHours = site.OpeningHours,
            IsActive = site.IsActive,
            EmployeeCount = 0,
            CreatedAt = site.CreatedAt
        };
    }

    public async Task<SiteDto?> UpdateSiteAsync(int id, UpdateSiteDto dto, int currentUserId, UserRole currentUserRole)
    {
        var site = await _context.Sites
            .Include(s => s.Company)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (site == null)
            return null;

        // Verifica permessi
        if (currentUserRole == UserRole.Owner)
        {
            var owner = await _context.Users.FindAsync(currentUserId);
            if (owner?.CompanyId != site.CompanyId)
            {
                throw new UnauthorizedException("Puoi modificare solo sedi della tua azienda");
            }
        }
        else if (currentUserRole == UserRole.Manager)
        {
            throw new UnauthorizedException("I Manager non possono modificare le sedi");
        }

        // Validazione: Se viene assegnato un Manager, verifica che appartenga alla Company
        if (dto.ManagerId.HasValue)
        {
            var manager = await _context.Users.FindAsync(dto.ManagerId.Value);
            if (manager == null)
            {
                throw new BadRequestException("Manager non trovato");
            }
            if (manager.CompanyId != site.CompanyId)
            {
                throw new BadRequestException("Il Manager deve appartenere alla stessa azienda della sede");
            }
            if (manager.Role != UserRole.Manager)
            {
                throw new BadRequestException("L'utente selezionato non ha il ruolo di Manager");
            }
        }

        // Aggiorna i campi
        if (!string.IsNullOrWhiteSpace(dto.Name))
            site.Name = dto.Name;

        if (!string.IsNullOrWhiteSpace(dto.Address))
            site.Address = dto.Address;

        if (!string.IsNullOrWhiteSpace(dto.City))
            site.City = dto.City;

        if (dto.PostalCode != null)
            site.PostalCode = dto.PostalCode;

        if (dto.PhoneNumber != null)
            site.PhoneNumber = dto.PhoneNumber;

        if (dto.ManagerId.HasValue)
            site.ManagerId = dto.ManagerId;

        if (dto.OpeningHours != null)
            site.OpeningHours = dto.OpeningHours;

        if (dto.IsActive.HasValue)
            site.IsActive = dto.IsActive.Value;

        site.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Sede {SiteId} aggiornata da utente {UserId}", id, currentUserId);

        // Ricarica con le relazioni
        await _context.Entry(site).Reference(s => s.Manager).LoadAsync();
        await _context.Entry(site).Collection(s => s.Employees).LoadAsync();

        return new SiteDto
        {
            Id = site.Id,
            CompanyId = site.CompanyId,
            CompanyName = site.Company.Name,
            Name = site.Name,
            Address = site.Address,
            City = site.City,
            PostalCode = site.PostalCode,
            PhoneNumber = site.PhoneNumber,
            ManagerId = site.ManagerId,
            ManagerName = site.Manager?.FullName,
            OpeningHours = site.OpeningHours,
            IsActive = site.IsActive,
            EmployeeCount = site.Employees.Count(e => e.IsActive),
            CreatedAt = site.CreatedAt
        };
    }

    public async Task<bool> DeactivateSiteAsync(int id, int currentUserId, UserRole currentUserRole)
    {
        var site = await _context.Sites
            .Include(s => s.Employees)
            .Include(s => s.Shifts)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (site == null)
            return false;

        // Verifica permessi
        if (currentUserRole == UserRole.Owner)
        {
            var owner = await _context.Users.FindAsync(currentUserId);
            if (owner?.CompanyId != site.CompanyId)
            {
                throw new UnauthorizedException("Puoi disattivare solo sedi della tua azienda");
            }
        }
        else if (currentUserRole == UserRole.Manager)
        {
            throw new UnauthorizedException("I Manager non possono disattivare le sedi");
        }

        // Validazione: NON permettere disattivazione se ci sono turni futuri attivi
        var now = DateTime.UtcNow;
        var hasFutureShifts = await _context.Shifts
            .AnyAsync(s => s.SiteId == id && s.StartTime > now && s.Status == ShiftStatus.Scheduled);

        if (hasFutureShifts)
        {
            throw new BadRequestException("Non puoi disattivare una sede con turni futuri attivi");
        }

        // Validazione: NON permettere disattivazione se ci sono dipendenti attivi assegnati
        var hasActiveEmployees = site.Employees.Any(e => e.IsActive);
        if (hasActiveEmployees)
        {
            throw new BadRequestException("Non puoi disattivare una sede con dipendenti attivi. Riassegna prima i dipendenti ad un'altra sede.");
        }

        // Soft delete
        site.IsActive = false;
        site.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Sede {SiteId} disattivata da utente {UserId}", id, currentUserId);

        return true;
    }
}
