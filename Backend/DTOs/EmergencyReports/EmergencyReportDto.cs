using Turna.Backend.DTOs.Users;
using Turna.Backend.Models;

namespace Turna.Backend.DTOs.EmergencyReports;

/// <summary>
/// DTO per la visualizzazione di una segnalazione di emergenza
/// </summary>
public class EmergencyReportDto
{
    public int Id { get; set; }
    public int ReportedByUserId { get; set; }
    public string ReportedByUserName { get; set; } = string.Empty;
    public int SiteId { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public int? RelatedShiftId { get; set; }
    public DateTime? IncidentDate { get; set; }
    public string? ResponseNotes { get; set; }
    public int? ResolvedByUserId { get; set; }
    public string? ResolvedByUserName { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// DTO per la creazione di una nuova segnalazione
/// </summary>
public class CreateEmergencyReportDto
{
    public int SiteId { get; set; }
    public EmergencyType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public EmergencyPriority Priority { get; set; } = EmergencyPriority.Medium;
    public int? RelatedShiftId { get; set; }
    public DateTime? IncidentDate { get; set; }
}

/// <summary>
/// DTO per l'aggiornamento dello stato di una segnalazione (da parte del manager/owner)
/// </summary>
public class UpdateEmergencyReportStatusDto
{
    public EmergencyStatus Status { get; set; }
    public string? ResponseNotes { get; set; }
}

/// <summary>
/// DTO per i filtri di ricerca delle segnalazioni
/// </summary>
public class EmergencyReportFilterDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int? SiteId { get; set; }
    public EmergencyType? Type { get; set; }
    public EmergencyStatus? Status { get; set; }
    public EmergencyPriority? Priority { get; set; }
    public int? ReportedByUserId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}
