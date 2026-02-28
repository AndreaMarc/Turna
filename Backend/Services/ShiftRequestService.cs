using Microsoft.EntityFrameworkCore;
using Turna.Backend.Configuration;
using Turna.Backend.DTOs.ShiftRequests;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;

namespace Turna.Backend.Services;

public interface IShiftRequestService
{
    Task<PagedResponse<ShiftRequestDto>> GetShiftRequestsAsync(ShiftRequestFilterDto filter, int currentUserId, UserRole currentUserRole);
    Task<ShiftRequestDto?> GetShiftRequestByIdAsync(int id, int currentUserId, UserRole currentUserRole);
    Task<ShiftRequestDto> CreateShiftRequestAsync(CreateShiftRequestDto dto, int employeeId);
    Task<ShiftRequestDto> ReviewShiftRequestAsync(int id, ReviewShiftRequestDto dto, int approverId);
    Task<bool> CancelShiftRequestAsync(int id, int employeeId);
}

public class ShiftRequestService : IShiftRequestService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ShiftRequestService> _logger;

    public ShiftRequestService(ApplicationDbContext context, ILogger<ShiftRequestService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PagedResponse<ShiftRequestDto>> GetShiftRequestsAsync(
        ShiftRequestFilterDto filter,
        int currentUserId,
        UserRole currentUserRole)
    {
        var query = _context.ShiftRequests
            .Include(r => r.Employee)
            .Include(r => r.Shift)
                .ThenInclude(s => s!.Site)
            .Include(r => r.SwapWithEmployee)
            .Include(r => r.Approver)
            .AsQueryable();

        // Filtri basati su ruolo
        if (currentUserRole == UserRole.Employee)
        {
            query = query.Where(r => r.EmployeeId == currentUserId);
        }
        else if (currentUserRole == UserRole.Manager)
        {
            var user = await _context.Users.Include(u => u.Site).FirstOrDefaultAsync(u => u.Id == currentUserId);
            if (user?.SiteId != null)
            {
                query = query.Where(r => r.Employee.SiteId == user.SiteId);
            }
        }
        else if (currentUserRole == UserRole.Owner)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == currentUserId);
            if (user?.CompanyId != null)
            {
                query = query.Where(r => r.Employee.Site!.CompanyId == user.CompanyId);
            }
        }

        // Applica filtri aggiuntivi
        if (filter.EmployeeId.HasValue)
            query = query.Where(r => r.EmployeeId == filter.EmployeeId);

        if (filter.ApprovedBy.HasValue)
            query = query.Where(r => r.ApprovedBy == filter.ApprovedBy);

        if (filter.Type.HasValue)
            query = query.Where(r => r.Type == filter.Type.Value);

        if (filter.Status.HasValue)
            query = query.Where(r => r.Status == filter.Status.Value);

        if (filter.StartDate.HasValue)
            query = query.Where(r => r.RequestedDateStart >= filter.StartDate.Value);

        if (filter.EndDate.HasValue)
            query = query.Where(r => r.RequestedDateStart <= filter.EndDate.Value);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);

        var requests = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new ShiftRequestDto
            {
                Id = r.Id,
                EmployeeId = r.EmployeeId,
                EmployeeName = r.Employee.FullName,
                ShiftId = r.ShiftId,
                ShiftDetails = r.Shift != null
                    ? $"{r.Shift.Site.Name} - {r.Shift.StartTime:dd/MM/yyyy HH:mm}"
                    : null,
                Type = r.Type.ToString(),
                Status = r.Status.ToString(),
                RequestedDateStart = r.RequestedDateStart,
                RequestedDateEnd = r.RequestedDateEnd,
                Reason = r.Reason,
                SwapWithEmployeeId = r.SwapWithEmployeeId,
                SwapWithEmployeeName = r.SwapWithEmployee != null ? r.SwapWithEmployee.FullName : null,
                ApprovedBy = r.ApprovedBy,
                ApprovedByName = r.Approver != null ? r.Approver.FullName : null,
                ApprovedAt = r.ApprovedAt,
                RejectionReason = r.RejectionReason,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return new PagedResponse<ShiftRequestDto>
        {
            Success = true,
            Data = requests,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            Message = $"Trovate {totalCount} richieste"
        };
    }

    public async Task<ShiftRequestDto?> GetShiftRequestByIdAsync(int id, int currentUserId, UserRole currentUserRole)
    {
        var request = await _context.ShiftRequests
            .Include(r => r.Employee)
            .Include(r => r.Shift)
                .ThenInclude(s => s!.Site)
            .Include(r => r.SwapWithEmployee)
            .Include(r => r.Approver)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null)
            return null;

        // Verifica permessi
        if (currentUserRole == UserRole.Employee && request.EmployeeId != currentUserId)
            throw new UnauthorizedException("Non puoi visualizzare richieste di altri dipendenti");

        return new ShiftRequestDto
        {
            Id = request.Id,
            EmployeeId = request.EmployeeId,
            EmployeeName = request.Employee.FullName,
            ShiftId = request.ShiftId,
            ShiftDetails = request.Shift != null
                ? $"{request.Shift.Site.Name} - {request.Shift.StartTime:dd/MM/yyyy HH:mm}"
                : null,
            Type = request.Type.ToString(),
            Status = request.Status.ToString(),
            RequestedDateStart = request.RequestedDateStart,
            RequestedDateEnd = request.RequestedDateEnd,
            Reason = request.Reason,
            SwapWithEmployeeId = request.SwapWithEmployeeId,
            SwapWithEmployeeName = request.SwapWithEmployee?.FullName,
            ApprovedBy = request.ApprovedBy,
            ApprovedByName = request.Approver?.FullName,
            ApprovedAt = request.ApprovedAt,
            RejectionReason = request.RejectionReason,
            CreatedAt = request.CreatedAt
        };
    }

    public async Task<ShiftRequestDto> CreateShiftRequestAsync(CreateShiftRequestDto dto, int employeeId)
    {
        var employee = await _context.Users.FindAsync(employeeId);
        if (employee == null || !employee.IsActive)
            throw new NotFoundException("Dipendente non trovato");

        // Validazioni specifiche per tipo richiesta
        if (dto.Type == RequestType.Leave)
        {
            if (!dto.RequestedDateEnd.HasValue)
                throw new BusinessException("Data fine obbligatoria per richieste di ferie");

            if (dto.RequestedDateEnd.Value < dto.RequestedDateStart)
                throw new BusinessException("La data di fine deve essere successiva alla data di inizio");
        }
        else if (dto.Type == RequestType.SwapShift)
        {
            if (!dto.ShiftId.HasValue)
                throw new BusinessException("Turno da scambiare obbligatorio");

            var shiftToSwap = await _context.Shifts.FindAsync(dto.ShiftId.Value);
            if (shiftToSwap == null || shiftToSwap.EmployeeId != employeeId)
                throw new BusinessException("Turno non valido o non assegnato a te");

            if (dto.SwapWithEmployeeId.HasValue)
            {
                var swapWithEmployee = await _context.Users.FindAsync(dto.SwapWithEmployeeId.Value);
                if (swapWithEmployee == null || !swapWithEmployee.IsActive)
                    throw new BusinessException("Dipendente con cui scambiare non valido");
            }
        }

        var shiftRequest = new ShiftRequest
        {
            EmployeeId = employeeId,
            ShiftId = dto.ShiftId,
            Type = dto.Type,
            Status = RequestStatus.Pending,
            RequestedDateStart = dto.RequestedDateStart,
            RequestedDateEnd = dto.RequestedDateEnd,
            Reason = dto.Reason,
            SwapWithEmployeeId = dto.SwapWithEmployeeId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.ShiftRequests.Add(shiftRequest);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Richiesta turno creata: {RequestId} da dipendente {EmployeeId}",
            shiftRequest.Id, employeeId);

        // Crea notifica per i manager della sede
        if (employee.SiteId.HasValue)
        {
            var managers = await _context.Users
                .Where(u => u.SiteId == employee.SiteId && u.Role == UserRole.Manager && u.IsActive)
                .ToListAsync();

            foreach (var manager in managers)
            {
                var notification = new Notification
                {
                    UserId = manager.Id,
                    Title = "Nuova richiesta turno",
                    Message = $"{employee.FullName} ha inviato una richiesta di {dto.Type}",
                    Type = NotificationType.SwapRequest,
                    IsRead = false,
                    RelatedEntityType = "ShiftRequest",
                    RelatedEntityId = shiftRequest.Id,
                    SentAt = DateTime.UtcNow
                };
                _context.Notifications.Add(notification);
            }
            await _context.SaveChangesAsync();
        }

        return (await GetShiftRequestByIdAsync(shiftRequest.Id, employeeId, UserRole.Employee))!;
    }

    public async Task<ShiftRequestDto> ReviewShiftRequestAsync(int id, ReviewShiftRequestDto dto, int approverId)
    {
        var request = await _context.ShiftRequests
            .Include(r => r.Employee)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null)
            throw new NotFoundException("Richiesta non trovata");

        if (request.Status != RequestStatus.Pending)
            throw new BusinessException("La richiesta è già stata processata");

        request.Status = dto.Approved ? RequestStatus.Approved : RequestStatus.Rejected;
        request.ApprovedBy = approverId;
        request.ApprovedAt = DateTime.UtcNow;
        request.RejectionReason = dto.Approved ? null : dto.RejectionReason;
        request.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Richiesta turno {RequestId} {Status} da {ApproverId}",
            id, request.Status, approverId);

        // Crea notifica per il dipendente
        var notification = new Notification
        {
            UserId = request.EmployeeId,
            Title = dto.Approved ? "Richiesta approvata" : "Richiesta rifiutata",
            Message = dto.Approved
                ? $"La tua richiesta di {request.Type} è stata approvata"
                : $"La tua richiesta di {request.Type} è stata rifiutata",
            Type = dto.Approved ? NotificationType.RequestApproved : NotificationType.RequestRejected,
            IsRead = false,
            RelatedEntityType = "ShiftRequest",
            RelatedEntityId = id,
            SentAt = DateTime.UtcNow
        };
        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();

        return (await GetShiftRequestByIdAsync(id, approverId, UserRole.Manager))!;
    }

    public async Task<bool> CancelShiftRequestAsync(int id, int employeeId)
    {
        var request = await _context.ShiftRequests.FindAsync(id);

        if (request == null)
            return false;

        if (request.EmployeeId != employeeId)
            throw new UnauthorizedException("Non puoi cancellare richieste di altri dipendenti");

        if (request.Status != RequestStatus.Pending)
            throw new BusinessException("Puoi cancellare solo richieste in attesa");

        request.Status = RequestStatus.Cancelled;
        request.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Richiesta turno {RequestId} cancellata da dipendente {EmployeeId}", id, employeeId);

        return true;
    }
}
