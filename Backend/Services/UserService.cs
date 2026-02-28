using Microsoft.EntityFrameworkCore;
using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Users;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;

namespace Turna.Backend.Services;

public interface IUserService
{
    Task<PagedResponse<UserDto>> GetUsersAsync(UserFilterDto filter, int currentUserId, UserRole currentUserRole);
    Task<UserDto?> GetUserByIdAsync(int id, int currentUserId, UserRole currentUserRole);
    Task<UserDto> CreateUserAsync(CreateUserDto dto, int createdBy);
    Task<UserDto?> UpdateUserAsync(int id, UpdateUserDto dto, int currentUserId);
    Task<bool> DeactivateUserAsync(int id, int currentUserId);
}

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UserService> _logger;

    public UserService(ApplicationDbContext context, ILogger<UserService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PagedResponse<UserDto>> GetUsersAsync(
        UserFilterDto filter,
        int currentUserId,
        UserRole currentUserRole)
    {
        var query = _context.Users
            .Include(u => u.Company)
            .Include(u => u.Site)
            .AsQueryable();

        // Filtri basati su ruolo
        if (currentUserRole == UserRole.Manager)
        {
            var user = await _context.Users.FindAsync(currentUserId);
            if (user?.SiteId != null)
            {
                query = query.Where(u => u.SiteId == user.SiteId);
            }
        }
        else if (currentUserRole == UserRole.Owner)
        {
            var user = await _context.Users.FindAsync(currentUserId);
            if (user?.CompanyId != null)
            {
                query = query.Where(u => u.CompanyId == user.CompanyId);
            }
        }

        // Applica filtri aggiuntivi
        if (filter.Role.HasValue)
            query = query.Where(u => u.Role == filter.Role.Value);

        if (filter.CompanyId.HasValue)
            query = query.Where(u => u.CompanyId == filter.CompanyId);

        if (filter.SiteId.HasValue)
            query = query.Where(u => u.SiteId == filter.SiteId);

        if (filter.IsActive.HasValue)
            query = query.Where(u => u.IsActive == filter.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var searchLower = filter.Search.ToLower();
            query = query.Where(u =>
                u.Email.ToLower().Contains(searchLower) ||
                u.FirstName.ToLower().Contains(searchLower) ||
                u.LastName.ToLower().Contains(searchLower));
        }

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);

        var users = await query
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Email = u.Email,
                FirstName = u.FirstName,
                LastName = u.LastName,
                FullName = u.FullName,
                PhoneNumber = u.PhoneNumber,
                Role = u.Role,
                CompanyId = u.CompanyId,
                CompanyName = u.Company != null ? u.Company.Name : null,
                SiteId = u.SiteId,
                SiteName = u.Site != null ? u.Site.Name : null,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return new PagedResponse<UserDto>
        {
            Success = true,
            Data = users,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            Message = $"Trovati {totalCount} utenti"
        };
    }

    public async Task<UserDto?> GetUserByIdAsync(int id, int currentUserId, UserRole currentUserRole)
    {
        var user = await _context.Users
            .Include(u => u.Company)
            .Include(u => u.Site)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
            return null;

        // Verifica permessi
        if (currentUserRole == UserRole.Manager)
        {
            var currentUser = await _context.Users.FindAsync(currentUserId);
            if (currentUser?.SiteId != user.SiteId)
                throw new UnauthorizedException("Non puoi visualizzare utenti di altre sedi");
        }
        else if (currentUserRole == UserRole.Owner)
        {
            var currentUser = await _context.Users.FindAsync(currentUserId);
            if (currentUser?.CompanyId != user.CompanyId)
                throw new UnauthorizedException("Non puoi visualizzare utenti di altre aziende");
        }

        return new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role,
            CompanyId = user.CompanyId,
            CompanyName = user.Company?.Name,
            SiteId = user.SiteId,
            SiteName = user.Site?.Name,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<UserDto> CreateUserAsync(CreateUserDto dto, int createdBy)
    {
        // Verifica email univoca
        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (existingUser != null)
            throw new ConflictException("Email già registrata");

        // Validazione: SiteId OBBLIGATORIO per Manager/Employee
        if (dto.Role == UserRole.Manager || dto.Role == UserRole.Employee)
        {
            if (!dto.SiteId.HasValue)
            {
                throw new BadRequestException("La sede è obbligatoria per utenti con ruolo Manager o Employee");
            }
        }

        // Validazioni
        if (dto.CompanyId.HasValue)
        {
            var company = await _context.Companies.FindAsync(dto.CompanyId.Value);
            if (company == null || !company.IsActive)
                throw new NotFoundException("Azienda non trovata o non attiva");
        }

        if (dto.SiteId.HasValue)
        {
            var site = await _context.Sites.FindAsync(dto.SiteId.Value);
            if (site == null || !site.IsActive)
                throw new NotFoundException("Sede non trovata o non attiva");

            // Validazione: La sede deve appartenere alla stessa Company dell'utente
            if (dto.CompanyId.HasValue && site.CompanyId != dto.CompanyId.Value)
            {
                throw new BadRequestException("La sede selezionata non appartiene all'azienda dell'utente");
            }
        }

        var user = new User
        {
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            PhoneNumber = dto.PhoneNumber,
            Role = dto.Role,
            CompanyId = dto.CompanyId,
            SiteId = dto.SiteId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Utente creato: {UserId} ({Email}) da {CreatedBy}", user.Id, user.Email, createdBy);

        return (await GetUserByIdAsync(user.Id, createdBy, UserRole.SuperAdmin))!;
    }

    public async Task<UserDto?> UpdateUserAsync(int id, UpdateUserDto dto, int currentUserId)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
            return null;

        if (!string.IsNullOrEmpty(dto.Email) && dto.Email != user.Email)
        {
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (existingUser != null)
                throw new ConflictException("Email già registrata");
            user.Email = dto.Email;
        }

        if (!string.IsNullOrEmpty(dto.FirstName))
            user.FirstName = dto.FirstName;

        if (!string.IsNullOrEmpty(dto.LastName))
            user.LastName = dto.LastName;

        if (dto.PhoneNumber != null)
            user.PhoneNumber = dto.PhoneNumber;

        if (dto.Role.HasValue)
        {
            user.Role = dto.Role.Value;

            // Validazione: Se diventa Manager/Employee, deve avere una sede
            if ((dto.Role.Value == UserRole.Manager || dto.Role.Value == UserRole.Employee) && !user.SiteId.HasValue && !dto.SiteId.HasValue)
            {
                throw new BadRequestException("La sede è obbligatoria per utenti con ruolo Manager o Employee");
            }
        }

        if (dto.CompanyId.HasValue)
            user.CompanyId = dto.CompanyId;

        if (dto.SiteId.HasValue)
        {
            // Validazione: La sede deve appartenere alla stessa Company dell'utente
            var site = await _context.Sites.FindAsync(dto.SiteId.Value);
            if (site == null || !site.IsActive)
            {
                throw new NotFoundException("Sede non trovata o non attiva");
            }
            if (user.CompanyId.HasValue && site.CompanyId != user.CompanyId.Value)
            {
                throw new BadRequestException("La sede selezionata non appartiene all'azienda dell'utente");
            }

            user.SiteId = dto.SiteId;
        }

        if (dto.IsActive.HasValue)
            user.IsActive = dto.IsActive.Value;

        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Utente aggiornato: {UserId}", id);

        return await GetUserByIdAsync(id, currentUserId, UserRole.SuperAdmin);
    }

    public async Task<bool> DeactivateUserAsync(int id, int currentUserId)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
            return false;

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Utente disattivato: {UserId} da {CurrentUserId}", id, currentUserId);

        return true;
    }
}
