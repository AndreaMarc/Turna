using Microsoft.EntityFrameworkCore;
using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Shifts;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;

namespace Turna.Backend.Services;

public interface IShiftService
{
    Task<PagedResponse<ShiftDto>> GetShiftsAsync(ShiftFilterDto filter, int currentUserId, UserRole currentUserRole);
    Task<ShiftDto?> GetShiftByIdAsync(int id, int currentUserId, UserRole currentUserRole);
    Task<ShiftDto> CreateShiftAsync(CreateShiftDto dto, int createdBy);
    Task<ShiftDto?> UpdateShiftAsync(int id, UpdateShiftDto dto, int currentUserId);
    Task<bool> DeleteShiftAsync(int id, int currentUserId);
    Task<ShiftDto> ClockInAsync(int shiftId, int employeeId);
    Task<ShiftDto> ClockOutAsync(int shiftId, int employeeId);
}

public class ShiftService : IShiftService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ShiftService> _logger;

    public ShiftService(ApplicationDbContext context, ILogger<ShiftService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PagedResponse<ShiftDto>> GetShiftsAsync(ShiftFilterDto filter, int currentUserId, UserRole currentUserRole)
    {
        var query = _context.Shifts
            .Include(s => s.Site)
            .Include(s => s.Employee)
            .Include(s => s.Creator)
            .AsQueryable();

        // Filtri basati su ruolo
        if (currentUserRole == UserRole.Employee)
        {
            query = query.Where(s => s.EmployeeId == currentUserId);
        }
        else if (currentUserRole == UserRole.Manager)
        {
            var user = await _context.Users.FindAsync(currentUserId);
            if (user?.SiteId != null)
            {
                query = query.Where(s => s.SiteId == user.SiteId);
            }
        }
        else if (currentUserRole == UserRole.Owner)
        {
            var user = await _context.Users.FindAsync(currentUserId);
            if (user?.CompanyId != null)
            {
                query = query.Where(s => s.Site.CompanyId == user.CompanyId);
            }
        }

        // Applica filtri aggiuntivi
        if (filter.SiteId.HasValue)
            query = query.Where(s => s.SiteId == filter.SiteId);

        if (filter.EmployeeId.HasValue)
            query = query.Where(s => s.EmployeeId == filter.EmployeeId);

        if (filter.StartDate.HasValue)
            query = query.Where(s => s.StartTime >= filter.StartDate.Value);

        if (filter.EndDate.HasValue)
            query = query.Where(s => s.EndTime <= filter.EndDate.Value);

        if (filter.Status.HasValue)
            query = query.Where(s => s.Status == filter.Status.Value);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);

        var shifts = await query
            .OrderByDescending(s => s.StartTime)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(s => new ShiftDto
            {
                Id = s.Id,
                SiteId = s.SiteId,
                SiteName = s.Site.Name,
                EmployeeId = s.EmployeeId,
                EmployeeName = s.Employee != null ? s.Employee.FullName : null,
                Role = s.Role,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                Status = s.Status.ToString(),
                Notes = s.Notes,
                ActualStartTime = s.ActualStartTime,
                ActualEndTime = s.ActualEndTime,
                HoursWorked = s.HoursWorked,
                CreatedBy = s.CreatedBy,
                CreatedByName = s.Creator.FullName,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync();

        return new PagedResponse<ShiftDto>
        {
            Success = true,
            Data = shifts,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            Message = $"Trovati {totalCount} turni"
        };
    }

    public async Task<ShiftDto?> GetShiftByIdAsync(int id, int currentUserId, UserRole currentUserRole)
    {
        var shift = await _context.Shifts
            .Include(s => s.Site)
            .Include(s => s.Employee)
            .Include(s => s.Creator)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shift == null)
            return null;

        // Verifica permessi
        if (currentUserRole == UserRole.Employee && shift.EmployeeId != currentUserId)
            throw new UnauthorizedException("Non puoi visualizzare turni di altri dipendenti");

        return new ShiftDto
        {
            Id = shift.Id,
            SiteId = shift.SiteId,
            SiteName = shift.Site.Name,
            EmployeeId = shift.EmployeeId,
            EmployeeName = shift.Employee?.FullName,
            Role = shift.Role,
            StartTime = shift.StartTime,
            EndTime = shift.EndTime,
            Status = shift.Status.ToString(),
            Notes = shift.Notes,
            ActualStartTime = shift.ActualStartTime,
            ActualEndTime = shift.ActualEndTime,
            HoursWorked = shift.HoursWorked,
            CreatedBy = shift.CreatedBy,
            CreatedByName = shift.Creator.FullName,
            CreatedAt = shift.CreatedAt
        };
    }

    public async Task<ShiftDto> CreateShiftAsync(CreateShiftDto dto, int createdBy)
    {
        // Validazione
        if (dto.EndTime <= dto.StartTime)
            throw new BusinessException("L'orario di fine deve essere successivo all'orario di inizio");

        var site = await _context.Sites.FindAsync(dto.SiteId);
        if (site == null || !site.IsActive)
            throw new NotFoundException("Sede non trovata o non attiva");

        // Validazione: Se Manager crea turno, SiteId deve essere la sua sede
        var creator = await _context.Users.FindAsync(createdBy);
        if (creator != null && creator.Role == UserRole.Manager)
        {
            if (creator.SiteId != dto.SiteId)
            {
                throw new UnauthorizedException("I Manager possono creare turni solo per la propria sede");
            }
        }

        if (dto.EmployeeId.HasValue)
        {
            var employee = await _context.Users.FindAsync(dto.EmployeeId.Value);
            if (employee == null || !employee.IsActive || employee.SiteId != dto.SiteId)
                throw new BusinessException("Dipendente non valido o non assegnato a questa sede");
        }

        var shift = new Shift
        {
            SiteId = dto.SiteId,
            EmployeeId = dto.EmployeeId,
            Role = dto.Role,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Status = ShiftStatus.Scheduled,
            Notes = dto.Notes,
            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Turno creato: {ShiftId} per dipendente {EmployeeId}", shift.Id, shift.EmployeeId);

        return (await GetShiftByIdAsync(shift.Id, createdBy, UserRole.SuperAdmin))!;
    }

    public async Task<ShiftDto?> UpdateShiftAsync(int id, UpdateShiftDto dto, int currentUserId)
    {
        var shift = await _context.Shifts.FindAsync(id);
        if (shift == null)
            return null;

        if (dto.EmployeeId.HasValue && dto.EmployeeId != shift.EmployeeId)
            shift.EmployeeId = dto.EmployeeId;

        if (!string.IsNullOrEmpty(dto.Role))
            shift.Role = dto.Role;

        if (dto.StartTime.HasValue)
            shift.StartTime = dto.StartTime.Value;

        if (dto.EndTime.HasValue)
            shift.EndTime = dto.EndTime.Value;

        if (dto.Status.HasValue)
            shift.Status = dto.Status.Value;

        if (dto.Notes != null)
            shift.Notes = dto.Notes;

        shift.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Turno aggiornato: {ShiftId}", id);

        return await GetShiftByIdAsync(id, currentUserId, UserRole.SuperAdmin);
    }

    public async Task<bool> DeleteShiftAsync(int id, int currentUserId)
    {
        var shift = await _context.Shifts.FindAsync(id);
        if (shift == null)
            return false;

        shift.Status = ShiftStatus.Cancelled;
        shift.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Turno cancellato: {ShiftId} da utente {UserId}", id, currentUserId);

        return true;
    }

    public async Task<ShiftDto> ClockInAsync(int shiftId, int employeeId)
    {
        var shift = await _context.Shifts.FindAsync(shiftId);

        if (shift == null)
            throw new NotFoundException("Turno non trovato");

        if (shift.EmployeeId != employeeId)
            throw new UnauthorizedException("Questo turno non è assegnato a te");

        if (shift.Status != ShiftStatus.Scheduled)
            throw new BusinessException("Il turno non è in stato Scheduled");

        if (shift.ActualStartTime.HasValue)
            throw new BusinessException("Clock in già effettuato");

        shift.ActualStartTime = DateTime.UtcNow;
        shift.Status = ShiftStatus.InProgress;
        shift.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Clock in per turno {ShiftId} da dipendente {EmployeeId}", shiftId, employeeId);

        return (await GetShiftByIdAsync(shiftId, employeeId, UserRole.Employee))!;
    }

    public async Task<ShiftDto> ClockOutAsync(int shiftId, int employeeId)
    {
        var shift = await _context.Shifts.FindAsync(shiftId);

        if (shift == null)
            throw new NotFoundException("Turno non trovato");

        if (shift.EmployeeId != employeeId)
            throw new UnauthorizedException("Questo turno non è assegnato a te");

        if (shift.Status != ShiftStatus.InProgress)
            throw new BusinessException("Il turno non è in corso");

        if (!shift.ActualStartTime.HasValue)
            throw new BusinessException("Devi prima effettuare il clock in");

        if (shift.ActualEndTime.HasValue)
            throw new BusinessException("Clock out già effettuato");

        shift.ActualEndTime = DateTime.UtcNow;
        shift.Status = ShiftStatus.Completed;
        shift.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Clock out per turno {ShiftId} da dipendente {EmployeeId}. Ore lavorate: {Hours}",
            shiftId, employeeId, shift.HoursWorked);

        return (await GetShiftByIdAsync(shiftId, employeeId, UserRole.Employee))!;
    }
}
