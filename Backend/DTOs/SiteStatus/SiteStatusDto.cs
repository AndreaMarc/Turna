namespace Turna.Backend.DTOs.SiteStatus;

/// <summary>
/// DTO per lo stato corrente di una sede
/// </summary>
public class SiteStatusDto
{
    public int SiteId { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public bool IsOpen { get; set; }
    public DateTime LastStatusChange { get; set; }
    public string ChangedByUserName { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

/// <summary>
/// DTO per cambiare lo stato di una sede
/// </summary>
public class ChangeSiteStatusDto
{
    public bool IsOpen { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// DTO per la panoramica delle sedi con dipendenti attivi
/// </summary>
public class SiteOverviewDto
{
    public int SiteId { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public bool IsOpen { get; set; }
    public DateTime? LastStatusChange { get; set; }
    public string? ChangedByUserName { get; set; }
    public int ActiveEmployeesCount { get; set; } // Dipendenti con turno in corso
    public int TotalEmployeesCount { get; set; } // Totale dipendenti della sede
    public int PresentEmployeesCount { get; set; } // Dipendenti attualmente presenti (check-in)
    public int ScheduledEmployeesToday { get; set; } // Dipendenti previsti oggi
    public string? ManagerName { get; set; }
}

/// <summary>
/// DTO per lo storico delle aperture/chiusure
/// </summary>
public class SiteStatusHistoryDto
{
    public int Id { get; set; }
    public int SiteId { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public bool WasOpened { get; set; }
    public DateTime Timestamp { get; set; }
    public string ChangedByUserName { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
