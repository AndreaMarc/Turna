using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

/// <summary>
/// Entità EmergencyReport - Gestisce le segnalazioni di urgenze/imprevisti da parte dei dipendenti
/// </summary>
[Table("EmergencyReports")]
public class EmergencyReport
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    /// <summary>
    /// ID dell'utente che ha creato la segnalazione (dipendente)
    /// </summary>
    [Required]
    public int ReportedByUserId { get; set; }

    /// <summary>
    /// ID della sede a cui si riferisce la segnalazione
    /// </summary>
    [Required]
    public int SiteId { get; set; }

    /// <summary>
    /// Tipo di emergenza/imprevisto
    /// </summary>
    [Required]
    public EmergencyType Type { get; set; }

    /// <summary>
    /// Titolo breve della segnalazione
    /// </summary>
    [Required]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Descrizione dettagliata della segnalazione
    /// </summary>
    [Required]
    [Column(TypeName = "text")]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Stato della segnalazione
    /// </summary>
    [Required]
    public EmergencyStatus Status { get; set; } = EmergencyStatus.Pending;

    /// <summary>
    /// Priorità della segnalazione
    /// </summary>
    [Required]
    public EmergencyPriority Priority { get; set; } = EmergencyPriority.Medium;

    /// <summary>
    /// ID del turno correlato (opzionale)
    /// </summary>
    public int? RelatedShiftId { get; set; }

    /// <summary>
    /// Data/ora dell'evento segnalato
    /// </summary>
    public DateTime? IncidentDate { get; set; }

    /// <summary>
    /// Note di risposta dal responsabile/owner
    /// </summary>
    [Column(TypeName = "text")]
    public string? ResponseNotes { get; set; }

    /// <summary>
    /// ID dell'utente che ha gestito la segnalazione (manager/owner)
    /// </summary>
    public int? ResolvedByUserId { get; set; }

    /// <summary>
    /// Data/ora di risoluzione
    /// </summary>
    public DateTime? ResolvedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("ReportedByUserId")]
    public virtual User ReportedByUser { get; set; } = null!;

    [ForeignKey("SiteId")]
    public virtual Site Site { get; set; } = null!;

    [ForeignKey("RelatedShiftId")]
    public virtual Shift? RelatedShift { get; set; }

    [ForeignKey("ResolvedByUserId")]
    public virtual User? ResolvedByUser { get; set; }
}

/// <summary>
/// Tipo di emergenza/imprevisto
/// </summary>
public enum EmergencyType
{
    Delay = 0,              // Ritardo
    Absence = 1,            // Assenza
    Illness = 2,            // Malattia
    Overcrowding = 3,       // Sovraffollamento
    EquipmentFailure = 4,   // Guasto attrezzature
    SafetyIssue = 5,        // Problema di sicurezza
    StaffShortage = 6,      // Carenza personale
    CustomerComplaint = 7,  // Reclamo cliente urgente
    Other = 99              // Altro
}

/// <summary>
/// Stato della segnalazione
/// </summary>
public enum EmergencyStatus
{
    Pending = 0,      // In attesa
    Acknowledged = 1, // Presa in carico
    InProgress = 2,   // In gestione
    Resolved = 3,     // Risolta
    Cancelled = 4     // Annullata
}

/// <summary>
/// Priorità della segnalazione
/// </summary>
public enum EmergencyPriority
{
    Low = 0,     // Bassa
    Medium = 1,  // Media
    High = 2,    // Alta
    Critical = 3 // Critica
}
