namespace Turna.Backend.DTOs.Dashboard;

/// <summary>
/// Statistiche generali per la dashboard
/// </summary>
public class DashboardStatsDto
{
    public int ShiftsToday { get; set; }
    public int ShiftsInProgress { get; set; }
    public double HoursWorkedThisMonth { get; set; }
    public int PendingRequests { get; set; }
    public int UnreadNotifications { get; set; }
    public int ActiveEmployees { get; set; }
    public int TotalSites { get; set; }
}

/// <summary>
/// Statistiche per singola sede (usato nella dashboard Owner)
/// </summary>
public class SiteDashboardDto
{
    public int SiteId { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int ShiftsToday { get; set; }
    public int ShiftsInProgress { get; set; }
    public int ActiveEmployees { get; set; }
    public int PendingRequests { get; set; }
    public double HoursWorkedThisMonth { get; set; }
    public string? ManagerName { get; set; }
}

/// <summary>
/// Dashboard completa per Owner con panoramica multi-sede
/// </summary>
public class CompanyDashboardDto
{
    public DashboardStatsDto Totals { get; set; } = new();
    public List<SiteDashboardDto> Sites { get; set; } = new();
}
