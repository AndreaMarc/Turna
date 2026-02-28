using Turna.Backend.Configuration;
using Turna.Backend.DTOs.SiteStatus;
using Turna.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Turna.Backend.Services;

public interface ISiteStatusService
{
    Task<SiteStatusDto?> GetSiteStatusAsync(int siteId);
    Task<List<SiteOverviewDto>> GetAllSitesOverviewAsync(int? companyId = null);
    Task<SiteStatusDto> ChangeSiteStatusAsync(int siteId, int userId, ChangeSiteStatusDto dto);
    Task<List<SiteStatusHistoryDto>> GetSiteStatusHistoryAsync(int siteId, DateTime? from = null, DateTime? to = null);
}

public class SiteStatusService : ISiteStatusService
{
    private readonly ApplicationDbContext _context;

    public SiteStatusService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SiteStatusDto?> GetSiteStatusAsync(int siteId)
    {
        var status = await _context.SiteStatuses
            .Include(s => s.Site)
            .Include(s => s.ChangedByUser)
            .FirstOrDefaultAsync(s => s.SiteId == siteId);

        if (status == null)
            return null;

        return new SiteStatusDto
        {
            SiteId = status.SiteId,
            SiteName = status.Site.Name,
            IsOpen = status.IsOpen,
            LastStatusChange = status.LastStatusChange,
            ChangedByUserName = status.ChangedByUser.FullName,
            Notes = status.Notes
        };
    }

    public async Task<List<SiteOverviewDto>> GetAllSitesOverviewAsync(int? companyId = null)
    {
        var now = DateTime.UtcNow;
        var today = now.Date;

        var query = _context.Sites
            .Where(s => s.IsActive)
            .AsQueryable();

        if (companyId.HasValue)
        {
            query = query.Where(s => s.CompanyId == companyId.Value);
        }

        var sites = await query
            .Include(s => s.Manager)
            .Select(s => new
            {
                Site = s,
                Status = _context.SiteStatuses
                    .Include(st => st.ChangedByUser)
                    .FirstOrDefault(st => st.SiteId == s.Id),
                ActiveEmployees = _context.Shifts
                    .Where(sh => sh.SiteId == s.Id &&
                                 sh.EmployeeId.HasValue &&
                                 sh.StartTime <= now &&
                                 sh.EndTime >= now &&
                                 (sh.Status == ShiftStatus.Scheduled || sh.Status == ShiftStatus.InProgress))
                    .Select(sh => sh.EmployeeId.Value)
                    .Distinct()
                    .Count(),
                TotalEmployees = _context.Users
                    .Count(u => u.SiteId == s.Id && u.IsActive),
                ScheduledToday = _context.Shifts
                    .Where(sh => sh.SiteId == s.Id &&
                                 sh.EmployeeId.HasValue &&
                                 sh.StartTime.Date == today &&
                                 sh.Status != ShiftStatus.Cancelled)
                    .Select(sh => sh.EmployeeId!.Value)
                    .Distinct()
                    .Count(),
                PresentEmployeeIds = _context.TimeEntries
                    .Where(te => te.SiteId == s.Id &&
                                te.Timestamp.Date == today)
                    .GroupBy(te => te.EmployeeId)
                    .Select(g => new
                    {
                        EmployeeId = g.Key,
                        LastEntryType = g.OrderByDescending(e => e.Timestamp).First().Type
                    })
                    .Where(x => x.LastEntryType == TimeEntryType.CheckIn)
                    .Select(x => x.EmployeeId)
                    .ToList()
            })
            .ToListAsync();

        return sites.Select(s => new SiteOverviewDto
        {
            SiteId = s.Site.Id,
            SiteName = s.Site.Name,
            Address = s.Site.Address,
            City = s.Site.City,
            IsOpen = s.Status?.IsOpen ?? false,
            LastStatusChange = s.Status?.LastStatusChange,
            ChangedByUserName = s.Status?.ChangedByUser?.FullName,
            ActiveEmployeesCount = s.ActiveEmployees,
            TotalEmployeesCount = s.TotalEmployees,
            PresentEmployeesCount = s.PresentEmployeeIds.Count,
            ScheduledEmployeesToday = s.ScheduledToday,
            ManagerName = s.Site.Manager?.FullName
        }).ToList();
    }

    public async Task<SiteStatusDto> ChangeSiteStatusAsync(int siteId, int userId, ChangeSiteStatusDto dto)
    {
        // Verifica che la sede esista
        var site = await _context.Sites
            .Include(s => s.Manager)
            .FirstOrDefaultAsync(s => s.Id == siteId && s.IsActive);

        if (site == null)
        {
            throw new InvalidOperationException("Sede non trovata o non attiva");
        }

        // Verifica che l'utente sia autorizzato (manager della sede o owner/superadmin)
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            throw new InvalidOperationException("Utente non trovato");
        }

        if (user.Role > UserRole.Owner && site.ManagerId != userId)
        {
            throw new UnauthorizedAccessException("Non sei autorizzato a modificare lo stato di questa sede");
        }

        var now = DateTime.UtcNow;

        // Trova o crea lo stato della sede
        var status = await _context.SiteStatuses
            .Include(s => s.ChangedByUser)
            .FirstOrDefaultAsync(s => s.SiteId == siteId);

        if (status == null)
        {
            status = new SiteStatus
            {
                SiteId = siteId,
                IsOpen = dto.IsOpen,
                LastStatusChange = now,
                ChangedByUserId = userId,
                Notes = dto.Notes
            };
            _context.SiteStatuses.Add(status);
        }
        else
        {
            // Non aggiornare se lo stato è già quello richiesto
            if (status.IsOpen == dto.IsOpen)
            {
                return new SiteStatusDto
                {
                    SiteId = status.SiteId,
                    SiteName = site.Name,
                    IsOpen = status.IsOpen,
                    LastStatusChange = status.LastStatusChange,
                    ChangedByUserName = status.ChangedByUser.FullName,
                    Notes = status.Notes
                };
            }

            status.IsOpen = dto.IsOpen;
            status.LastStatusChange = now;
            status.ChangedByUserId = userId;
            status.Notes = dto.Notes;
        }

        // Aggiungi allo storico
        var historyEntry = new SiteStatusHistory
        {
            SiteId = siteId,
            WasOpened = dto.IsOpen,
            Timestamp = now,
            ChangedByUserId = userId,
            Notes = dto.Notes
        };
        _context.SiteStatusHistories.Add(historyEntry);

        await _context.SaveChangesAsync();

        return new SiteStatusDto
        {
            SiteId = status.SiteId,
            SiteName = site.Name,
            IsOpen = status.IsOpen,
            LastStatusChange = status.LastStatusChange,
            ChangedByUserName = user.FullName,
            Notes = status.Notes
        };
    }

    public async Task<List<SiteStatusHistoryDto>> GetSiteStatusHistoryAsync(int siteId, DateTime? from = null, DateTime? to = null)
    {
        var query = _context.SiteStatusHistories
            .Where(h => h.SiteId == siteId)
            .Include(h => h.Site)
            .Include(h => h.ChangedByUser)
            .AsQueryable();

        if (from.HasValue)
        {
            query = query.Where(h => h.Timestamp >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(h => h.Timestamp <= to.Value);
        }

        var history = await query
            .OrderByDescending(h => h.Timestamp)
            .ToListAsync();

        return history.Select(h => new SiteStatusHistoryDto
        {
            Id = h.Id,
            SiteId = h.SiteId,
            SiteName = h.Site.Name,
            WasOpened = h.WasOpened,
            Timestamp = h.Timestamp,
            ChangedByUserName = h.ChangedByUser.FullName,
            Notes = h.Notes
        }).ToList();
    }
}
