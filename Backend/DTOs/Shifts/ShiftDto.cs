using System.ComponentModel.DataAnnotations;
using Turna.Backend.Models;

namespace Turna.Backend.DTOs.Shifts;

/// <summary>
/// DTO per la risposta con informazioni sul turno
/// </summary>
public class ShiftDto
{
    public int Id { get; set; }
    public int SiteId { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public int? EmployeeId { get; set; }
    public string? EmployeeName { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime? ActualStartTime { get; set; }
    public DateTime? ActualEndTime { get; set; }
    public double? HoursWorked { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO per creare un nuovo turno
/// </summary>
public class CreateShiftDto
{
    [Required(ErrorMessage = "SiteId obbligatorio")]
    public int SiteId { get; set; }

    public int? EmployeeId { get; set; }

    [Required(ErrorMessage = "Ruolo obbligatorio")]
    [MaxLength(100)]
    public string Role { get; set; } = string.Empty;

    [Required(ErrorMessage = "Orario inizio obbligatorio")]
    public DateTime StartTime { get; set; }

    [Required(ErrorMessage = "Orario fine obbligatorio")]
    public DateTime EndTime { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

/// <summary>
/// DTO per aggiornare un turno esistente
/// </summary>
public class UpdateShiftDto
{
    public int? EmployeeId { get; set; }

    [MaxLength(100)]
    public string? Role { get; set; }

    public DateTime? StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public ShiftStatus? Status { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

/// <summary>
/// DTO per filtri ricerca turni
/// </summary>
public class ShiftFilterDto
{
    public int? SiteId { get; set; }
    public int? EmployeeId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public ShiftStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
