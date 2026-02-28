using System.ComponentModel.DataAnnotations;
using Turna.Backend.Models;

namespace Turna.Backend.DTOs.ShiftRequests;

/// <summary>
/// DTO per la risposta con informazioni sulla richiesta turno
/// </summary>
public class ShiftRequestDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int? ShiftId { get; set; }
    public string? ShiftDetails { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime RequestedDateStart { get; set; }
    public DateTime? RequestedDateEnd { get; set; }
    public string? Reason { get; set; }
    public int? SwapWithEmployeeId { get; set; }
    public string? SwapWithEmployeeName { get; set; }
    public int? ApprovedBy { get; set; }
    public string? ApprovedByName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO per creare una nuova richiesta turno
/// </summary>
public class CreateShiftRequestDto
{
    [Required(ErrorMessage = "Tipo richiesta obbligatorio")]
    public RequestType Type { get; set; }

    public int? ShiftId { get; set; }

    [Required(ErrorMessage = "Data inizio obbligatoria")]
    public DateTime RequestedDateStart { get; set; }

    public DateTime? RequestedDateEnd { get; set; }

    [MaxLength(1000)]
    public string? Reason { get; set; }

    public int? SwapWithEmployeeId { get; set; }
}

/// <summary>
/// DTO per approvare/rifiutare una richiesta
/// </summary>
public class ReviewShiftRequestDto
{
    [Required]
    public bool Approved { get; set; }

    [MaxLength(500)]
    public string? RejectionReason { get; set; }
}

/// <summary>
/// DTO per filtri ricerca richieste turno
/// </summary>
public class ShiftRequestFilterDto
{
    public int? EmployeeId { get; set; }
    public int? ApprovedBy { get; set; }
    public RequestType? Type { get; set; }
    public RequestStatus? Status { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
