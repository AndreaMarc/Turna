using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

/// <summary>
/// Entità ShiftRequest - Rappresenta richieste di ferie, scambi turno, ecc.
/// </summary>
[Table("ShiftRequests")]
public class ShiftRequest
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int EmployeeId { get; set; }

    public int? ShiftId { get; set; }

    [Required]
    public RequestType Type { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    [Required]
    [Column(TypeName = "date")]
    public DateTime RequestedDateStart { get; set; }

    [Column(TypeName = "date")]
    public DateTime? RequestedDateEnd { get; set; }

    [Column(TypeName = "text")]
    public string? Reason { get; set; }

    /// <summary>
    /// ID del collega con cui si vuole scambiare il turno (solo per SwapShift)
    /// </summary>
    public int? SwapWithEmployeeId { get; set; }

    public int? ApprovedBy { get; set; }

    public DateTime? ApprovedAt { get; set; }

    [Column(TypeName = "text")]
    public string? RejectionReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("EmployeeId")]
    public virtual User Employee { get; set; } = null!;

    [ForeignKey("ShiftId")]
    public virtual Shift? Shift { get; set; }

    [ForeignKey("SwapWithEmployeeId")]
    public virtual User? SwapWithEmployee { get; set; }

    [ForeignKey("ApprovedBy")]
    public virtual User? Approver { get; set; }
}

/// <summary>
/// Tipo di richiesta
/// </summary>
public enum RequestType
{
    Leave = 0,          // Ferie/permessi
    SwapShift = 1,      // Scambio turno
    ExtraShift = 2,     // Richiesta turno extra
    Absence = 3         // Segnalazione assenza
}

/// <summary>
/// Stato della richiesta
/// </summary>
public enum RequestStatus
{
    Pending = 0,        // In attesa
    Approved = 1,       // Approvata
    Rejected = 2,       // Rifiutata
    Cancelled = 3       // Cancellata dall'utente
}
