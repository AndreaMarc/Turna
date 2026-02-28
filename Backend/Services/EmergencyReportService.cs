using Microsoft.EntityFrameworkCore;
using Turna.Backend.Configuration;
using Turna.Backend.DTOs.EmergencyReports;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;

namespace Turna.Backend.Services;

public interface IEmergencyReportService
{
    Task<PagedResponse<EmergencyReportDto>> GetEmergencyReportsAsync(EmergencyReportFilterDto filter, int userId, UserRole userRole);
    Task<EmergencyReportDto?> GetEmergencyReportByIdAsync(int id, int userId, UserRole userRole);
    Task<EmergencyReportDto> CreateEmergencyReportAsync(CreateEmergencyReportDto dto, int userId);
    Task<EmergencyReportDto> UpdateStatusAsync(int id, UpdateEmergencyReportStatusDto dto, int userId, UserRole userRole);
    Task<bool> DeleteEmergencyReportAsync(int id, int userId, UserRole userRole);
}

public class EmergencyReportService : IEmergencyReportService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<EmergencyReportService> _logger;

    public EmergencyReportService(ApplicationDbContext context, ILogger<EmergencyReportService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PagedResponse<EmergencyReportDto>> GetEmergencyReportsAsync(
        EmergencyReportFilterDto filter, int userId, UserRole userRole)
    {
        var query = _context.EmergencyReports
            .Include(e => e.ReportedByUser)
            .Include(e => e.Site)
            .Include(e => e.ResolvedByUser)
            .AsQueryable();

        // Filtro per ruolo utente
        if (userRole == UserRole.Employee)
        {
            // I dipendenti vedono solo le proprie segnalazioni
            query = query.Where(e => e.ReportedByUserId == userId);
        }
        else if (userRole == UserRole.Manager)
        {
            // I manager vedono solo le segnalazioni delle loro sedi
            var managerSiteIds = await _context.Sites
                .Where(s => s.ManagerId == userId)
                .Select(s => s.Id)
                .ToListAsync();

            query = query.Where(e => managerSiteIds.Contains(e.SiteId));
        }
        // Owner e SuperAdmin vedono tutte le segnalazioni

        // Applica filtri
        if (filter.SiteId.HasValue)
            query = query.Where(e => e.SiteId == filter.SiteId.Value);

        if (filter.Type.HasValue)
            query = query.Where(e => e.Type == filter.Type.Value);

        if (filter.Status.HasValue)
            query = query.Where(e => e.Status == filter.Status.Value);

        if (filter.Priority.HasValue)
            query = query.Where(e => e.Priority == filter.Priority.Value);

        if (filter.ReportedByUserId.HasValue)
            query = query.Where(e => e.ReportedByUserId == filter.ReportedByUserId.Value);

        if (filter.FromDate.HasValue)
            query = query.Where(e => e.CreatedAt >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(e => e.CreatedAt <= filter.ToDate.Value);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);

        var reports = await query
            .OrderByDescending(e => e.Priority)
            .ThenByDescending(e => e.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(e => new EmergencyReportDto
            {
                Id = e.Id,
                ReportedByUserId = e.ReportedByUserId,
                ReportedByUserName = e.ReportedByUser.FullName,
                SiteId = e.SiteId,
                SiteName = e.Site.Name,
                Type = e.Type.ToString(),
                Title = e.Title,
                Description = e.Description,
                Status = e.Status.ToString(),
                Priority = e.Priority.ToString(),
                RelatedShiftId = e.RelatedShiftId,
                IncidentDate = e.IncidentDate,
                ResponseNotes = e.ResponseNotes,
                ResolvedByUserId = e.ResolvedByUserId,
                ResolvedByUserName = e.ResolvedByUser != null ? e.ResolvedByUser.FullName : null,
                ResolvedAt = e.ResolvedAt,
                CreatedAt = e.CreatedAt,
                UpdatedAt = e.UpdatedAt
            })
            .ToListAsync();

        return new PagedResponse<EmergencyReportDto>
        {
            Success = true,
            Data = reports,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            Message = $"Trovate {totalCount} segnalazioni"
        };
    }

    public async Task<EmergencyReportDto?> GetEmergencyReportByIdAsync(int id, int userId, UserRole userRole)
    {
        var query = _context.EmergencyReports
            .Include(e => e.ReportedByUser)
            .Include(e => e.Site)
            .Include(e => e.ResolvedByUser)
            .Where(e => e.Id == id);

        // Verifica permessi
        if (userRole == UserRole.Employee)
        {
            query = query.Where(e => e.ReportedByUserId == userId);
        }
        else if (userRole == UserRole.Manager)
        {
            var managerSiteIds = await _context.Sites
                .Where(s => s.ManagerId == userId)
                .Select(s => s.Id)
                .ToListAsync();

            query = query.Where(e => managerSiteIds.Contains(e.SiteId));
        }

        var report = await query.FirstOrDefaultAsync();

        if (report == null)
            return null;

        return new EmergencyReportDto
        {
            Id = report.Id,
            ReportedByUserId = report.ReportedByUserId,
            ReportedByUserName = report.ReportedByUser.FullName,
            SiteId = report.SiteId,
            SiteName = report.Site.Name,
            Type = report.Type.ToString(),
            Title = report.Title,
            Description = report.Description,
            Status = report.Status.ToString(),
            Priority = report.Priority.ToString(),
            RelatedShiftId = report.RelatedShiftId,
            IncidentDate = report.IncidentDate,
            ResponseNotes = report.ResponseNotes,
            ResolvedByUserId = report.ResolvedByUserId,
            ResolvedByUserName = report.ResolvedByUser?.FullName,
            ResolvedAt = report.ResolvedAt,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt
        };
    }

    public async Task<EmergencyReportDto> CreateEmergencyReportAsync(CreateEmergencyReportDto dto, int userId)
    {
        // Verifica che la sede esista
        var site = await _context.Sites.FindAsync(dto.SiteId);
        if (site == null)
            throw new NotFoundException("Sede non trovata");

        // Verifica che l'utente appartenga alla sede
        var user = await _context.Users.FindAsync(userId);
        if (user == null || user.SiteId != dto.SiteId)
            throw new BusinessException("Non puoi creare segnalazioni per questa sede");

        var report = new EmergencyReport
        {
            ReportedByUserId = userId,
            SiteId = dto.SiteId,
            Type = dto.Type,
            Title = dto.Title,
            Description = dto.Description,
            Priority = dto.Priority,
            RelatedShiftId = dto.RelatedShiftId,
            IncidentDate = dto.IncidentDate,
            Status = EmergencyStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.EmergencyReports.Add(report);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Segnalazione {ReportId} creata da utente {UserId} per sede {SiteId}",
            report.Id, userId, dto.SiteId);

        // Invia notifica al manager della sede e all'owner
        await SendNotificationsForNewReportAsync(report, site);

        // Ricarica l'entità con le navigation properties
        await _context.Entry(report)
            .Reference(r => r.ReportedByUser)
            .LoadAsync();
        await _context.Entry(report)
            .Reference(r => r.Site)
            .LoadAsync();

        return new EmergencyReportDto
        {
            Id = report.Id,
            ReportedByUserId = report.ReportedByUserId,
            ReportedByUserName = report.ReportedByUser.FullName,
            SiteId = report.SiteId,
            SiteName = report.Site.Name,
            Type = report.Type.ToString(),
            Title = report.Title,
            Description = report.Description,
            Status = report.Status.ToString(),
            Priority = report.Priority.ToString(),
            RelatedShiftId = report.RelatedShiftId,
            IncidentDate = report.IncidentDate,
            ResponseNotes = report.ResponseNotes,
            ResolvedByUserId = report.ResolvedByUserId,
            ResolvedByUserName = null,
            ResolvedAt = report.ResolvedAt,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt
        };
    }

    public async Task<EmergencyReportDto> UpdateStatusAsync(
        int id, UpdateEmergencyReportStatusDto dto, int userId, UserRole userRole)
    {
        // Solo Manager, Owner e SuperAdmin possono aggiornare lo stato
        if (userRole == UserRole.Employee)
            throw new BusinessException("Non hai i permessi per aggiornare questa segnalazione");

        var report = await _context.EmergencyReports
            .Include(e => e.ReportedByUser)
            .Include(e => e.Site)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (report == null)
            throw new NotFoundException("Segnalazione non trovata");

        // Verifica che il manager possa gestire solo le sue sedi
        if (userRole == UserRole.Manager)
        {
            var managerSiteIds = await _context.Sites
                .Where(s => s.ManagerId == userId)
                .Select(s => s.Id)
                .ToListAsync();

            if (!managerSiteIds.Contains(report.SiteId))
                throw new BusinessException("Non hai i permessi per aggiornare questa segnalazione");
        }

        var previousStatus = report.Status;
        report.Status = dto.Status;
        report.ResponseNotes = dto.ResponseNotes;
        report.UpdatedAt = DateTime.UtcNow;

        if (dto.Status == EmergencyStatus.Resolved)
        {
            report.ResolvedByUserId = userId;
            report.ResolvedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Segnalazione {ReportId} aggiornata da utente {UserId}: {OldStatus} -> {NewStatus}",
            id, userId, previousStatus, dto.Status);

        // Invia notifica al dipendente che ha fatto la segnalazione
        await SendNotificationForStatusUpdateAsync(report);

        await _context.Entry(report)
            .Reference(r => r.ResolvedByUser)
            .LoadAsync();

        return new EmergencyReportDto
        {
            Id = report.Id,
            ReportedByUserId = report.ReportedByUserId,
            ReportedByUserName = report.ReportedByUser.FullName,
            SiteId = report.SiteId,
            SiteName = report.Site.Name,
            Type = report.Type.ToString(),
            Title = report.Title,
            Description = report.Description,
            Status = report.Status.ToString(),
            Priority = report.Priority.ToString(),
            RelatedShiftId = report.RelatedShiftId,
            IncidentDate = report.IncidentDate,
            ResponseNotes = report.ResponseNotes,
            ResolvedByUserId = report.ResolvedByUserId,
            ResolvedByUserName = report.ResolvedByUser?.FullName,
            ResolvedAt = report.ResolvedAt,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt
        };
    }

    public async Task<bool> DeleteEmergencyReportAsync(int id, int userId, UserRole userRole)
    {
        var report = await _context.EmergencyReports.FindAsync(id);

        if (report == null)
            return false;

        // Solo l'autore (se dipendente) o superiori possono eliminare
        if (userRole == UserRole.Employee && report.ReportedByUserId != userId)
            throw new BusinessException("Non hai i permessi per eliminare questa segnalazione");

        if (userRole == UserRole.Manager)
        {
            var managerSiteIds = await _context.Sites
                .Where(s => s.ManagerId == userId)
                .Select(s => s.Id)
                .ToListAsync();

            if (!managerSiteIds.Contains(report.SiteId))
                throw new BusinessException("Non hai i permessi per eliminare questa segnalazione");
        }

        _context.EmergencyReports.Remove(report);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Segnalazione {ReportId} eliminata da utente {UserId}", id, userId);

        return true;
    }

    private async Task SendNotificationsForNewReportAsync(EmergencyReport report, Site site)
    {
        var notifications = new List<Notification>();

        // Notifica al manager della sede (se presente)
        if (site.ManagerId.HasValue)
        {
            notifications.Add(new Notification
            {
                UserId = site.ManagerId.Value,
                Type = NotificationType.EmergencyReport,
                Title = $"Nuova segnalazione: {report.Title}",
                Message = $"È stata creata una nuova segnalazione di tipo {report.Type} con priorità {report.Priority} per la sede {site.Name}.",
                RelatedEntityType = "EmergencyReport",
                RelatedEntityId = report.Id,
                SentAt = DateTime.UtcNow
            });
        }

        // Notifica all'owner/superadmin dell'azienda
        var owners = await _context.Users
            .Where(u => u.CompanyId == site.CompanyId &&
                       (u.Role == UserRole.Owner || u.Role == UserRole.SuperAdmin))
            .ToListAsync();

        foreach (var owner in owners)
        {
            notifications.Add(new Notification
            {
                UserId = owner.Id,
                Type = NotificationType.EmergencyReport,
                Title = $"Nuova segnalazione: {report.Title}",
                Message = $"È stata creata una nuova segnalazione di tipo {report.Type} con priorità {report.Priority} per la sede {site.Name}.",
                RelatedEntityType = "EmergencyReport",
                RelatedEntityId = report.Id,
                SentAt = DateTime.UtcNow
            });
        }

        if (notifications.Any())
        {
            _context.Notifications.AddRange(notifications);
            await _context.SaveChangesAsync();
        }
    }

    private async Task SendNotificationForStatusUpdateAsync(EmergencyReport report)
    {
        var statusMessage = report.Status switch
        {
            EmergencyStatus.Acknowledged => "è stata presa in carico",
            EmergencyStatus.InProgress => "è in gestione",
            EmergencyStatus.Resolved => "è stata risolta",
            EmergencyStatus.Cancelled => "è stata annullata",
            _ => "è stata aggiornata"
        };

        var notification = new Notification
        {
            UserId = report.ReportedByUserId,
            Type = NotificationType.EmergencyReport,
            Title = $"Aggiornamento segnalazione: {report.Title}",
            Message = $"La tua segnalazione {statusMessage}. {(string.IsNullOrEmpty(report.ResponseNotes) ? "" : $"Note: {report.ResponseNotes}")}",
            RelatedEntityType = "EmergencyReport",
            RelatedEntityId = report.Id,
            SentAt = DateTime.UtcNow
        };

        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();
    }
}
