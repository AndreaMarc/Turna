using Microsoft.EntityFrameworkCore;
using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Dashboard;
using Turna.Backend.Models;

namespace Turna.Backend.Services;

public interface IDashboardService
{
    Task<DashboardStatsDto> GetUserDashboardAsync(int userId, UserRole role);
    Task<CompanyDashboardDto> GetCompanyDashboardAsync(int companyId);
    Task<SiteDashboardDto> GetSiteDashboardAsync(int siteId);
}

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;

    public DashboardService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardStatsDto> GetUserDashboardAsync(int userId, UserRole role)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return new DashboardStatsDto();

        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var stats = new DashboardStatsDto();

        if (role == UserRole.Employee)
        {
            // Employee: stats personali
            stats.ShiftsToday = await _context.Shifts
                .CountAsync(s => s.EmployeeId == userId && s.StartTime.Date == today && s.Status != ShiftStatus.Cancelled);

            stats.ShiftsInProgress = await _context.Shifts
                .CountAsync(s => s.EmployeeId == userId && s.Status == ShiftStatus.InProgress);

            stats.HoursWorkedThisMonth = await _context.Shifts
                .Where(s => s.EmployeeId == userId && s.Status == ShiftStatus.Completed
                    && s.ActualStartTime >= monthStart && s.ActualEndTime != null)
                .SumAsync(s => EF.Functions.DateDiffMinute(s.ActualStartTime!.Value, s.ActualEndTime!.Value)) / 60.0;

            stats.PendingRequests = await _context.ShiftRequests
                .CountAsync(r => r.EmployeeId == userId && r.Status == RequestStatus.Pending);

            stats.UnreadNotifications = await _context.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }
        else if (role == UserRole.Manager)
        {
            // Manager: stats della sua sede
            if (user.SiteId.HasValue)
            {
                var siteStats = await GetSiteDashboardAsync(user.SiteId.Value);
                stats.ShiftsToday = siteStats.ShiftsToday;
                stats.ShiftsInProgress = siteStats.ShiftsInProgress;
                stats.HoursWorkedThisMonth = siteStats.HoursWorkedThisMonth;
                stats.ActiveEmployees = siteStats.ActiveEmployees;
                stats.PendingRequests = siteStats.PendingRequests;
            }

            stats.UnreadNotifications = await _context.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }
        else if (role == UserRole.Owner)
        {
            // Owner: stats aggregate di tutte le sedi
            if (user.CompanyId.HasValue)
            {
                var companyDashboard = await GetCompanyDashboardAsync(user.CompanyId.Value);
                stats = companyDashboard.Totals;
            }

            stats.UnreadNotifications = await _context.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }
        else if (role == UserRole.SuperAdmin)
        {
            // SuperAdmin: stats globali
            stats.ShiftsToday = await _context.Shifts
                .CountAsync(s => s.StartTime.Date == today && s.Status != ShiftStatus.Cancelled);

            stats.ShiftsInProgress = await _context.Shifts
                .CountAsync(s => s.Status == ShiftStatus.InProgress);

            stats.HoursWorkedThisMonth = await _context.Shifts
                .Where(s => s.Status == ShiftStatus.Completed
                    && s.ActualStartTime >= monthStart && s.ActualEndTime != null)
                .SumAsync(s => EF.Functions.DateDiffMinute(s.ActualStartTime!.Value, s.ActualEndTime!.Value)) / 60.0;

            stats.PendingRequests = await _context.ShiftRequests
                .CountAsync(r => r.Status == RequestStatus.Pending);

            stats.ActiveEmployees = await _context.Users
                .CountAsync(u => u.IsActive && u.Role == UserRole.Employee);

            stats.TotalSites = await _context.Sites.CountAsync(s => s.IsActive);

            stats.UnreadNotifications = await _context.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }

        return stats;
    }

    public async Task<CompanyDashboardDto> GetCompanyDashboardAsync(int companyId)
    {
        var sites = await _context.Sites
            .Where(s => s.CompanyId == companyId && s.IsActive)
            .Include(s => s.Manager)
            .ToListAsync();

        var result = new CompanyDashboardDto();
        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        foreach (var site in sites)
        {
            var siteDto = await BuildSiteStats(site, today, monthStart);
            result.Sites.Add(siteDto);
        }

        // Calcola totali
        result.Totals = new DashboardStatsDto
        {
            ShiftsToday = result.Sites.Sum(s => s.ShiftsToday),
            ShiftsInProgress = result.Sites.Sum(s => s.ShiftsInProgress),
            HoursWorkedThisMonth = result.Sites.Sum(s => s.HoursWorkedThisMonth),
            PendingRequests = result.Sites.Sum(s => s.PendingRequests),
            ActiveEmployees = result.Sites.Sum(s => s.ActiveEmployees),
            TotalSites = sites.Count
        };

        return result;
    }

    public async Task<SiteDashboardDto> GetSiteDashboardAsync(int siteId)
    {
        var site = await _context.Sites
            .Include(s => s.Manager)
            .FirstOrDefaultAsync(s => s.Id == siteId);

        if (site == null)
            return new SiteDashboardDto { SiteId = siteId };

        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        return await BuildSiteStats(site, today, monthStart);
    }

    private async Task<SiteDashboardDto> BuildSiteStats(Site site, DateTime today, DateTime monthStart)
    {
        var shiftsToday = await _context.Shifts
            .CountAsync(s => s.SiteId == site.Id && s.StartTime.Date == today && s.Status != ShiftStatus.Cancelled);

        var shiftsInProgress = await _context.Shifts
            .CountAsync(s => s.SiteId == site.Id && s.Status == ShiftStatus.InProgress);

        var hoursWorked = await _context.Shifts
            .Where(s => s.SiteId == site.Id && s.Status == ShiftStatus.Completed
                && s.ActualStartTime >= monthStart && s.ActualEndTime != null)
            .SumAsync(s => EF.Functions.DateDiffMinute(s.ActualStartTime!.Value, s.ActualEndTime!.Value)) / 60.0;

        var activeEmployees = await _context.Users
            .CountAsync(u => u.SiteId == site.Id && u.IsActive && u.Role == UserRole.Employee);

        var pendingRequests = await _context.ShiftRequests
            .CountAsync(r => r.Shift != null && r.Shift.SiteId == site.Id && r.Status == RequestStatus.Pending);

        return new SiteDashboardDto
        {
            SiteId = site.Id,
            SiteName = site.Name,
            City = site.City,
            IsActive = site.IsActive,
            ShiftsToday = shiftsToday,
            ShiftsInProgress = shiftsInProgress,
            ActiveEmployees = activeEmployees,
            PendingRequests = pendingRequests,
            HoursWorkedThisMonth = Math.Round(hoursWorked, 1),
            ManagerName = site.Manager?.FullName
        };
    }
}
