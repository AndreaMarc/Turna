using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

/// <summary>
/// Entità TimeEntry - Registra le timbrature di entrata/uscita dei dipendenti
/// </summary>
[Table("TimeEntries")]
public class TimeEntry
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int EmployeeId { get; set; }

    [Required]
    public int SiteId { get; set; }

    /// <summary>
    /// Turno associato (se disponibile)
    /// </summary>
    public int? ShiftId { get; set; }

    [Required]
    public TimeEntryType Type { get; set; }

    /// <summary>
    /// Timestamp della timbratura
    /// </summary>
    [Required]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Coordinate GPS della timbratura (formato: "lat,lng")
    /// </summary>
    [MaxLength(50)]
    public string? GpsCoordinates { get; set; }

    /// <summary>
    /// Note aggiuntive
    /// </summary>
    [Column(TypeName = "text")]
    public string? Notes { get; set; }

    /// <summary>
    /// Indica se la timbratura è stata effettuata manualmente da un manager
    /// </summary>
    public bool IsManualEntry { get; set; } = false;

    /// <summary>
    /// ID del manager che ha effettuato la timbratura manuale
    /// </summary>
    public int? ManualEntryByUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("EmployeeId")]
    public virtual User Employee { get; set; } = null!;

    [ForeignKey("SiteId")]
    public virtual Site Site { get; set; } = null!;

    [ForeignKey("ShiftId")]
    public virtual Shift? Shift { get; set; }

    [ForeignKey("ManualEntryByUserId")]
    public virtual User? ManualEntryByUser { get; set; }
}

/// <summary>
/// Tipo di timbratura
/// </summary>
public enum TimeEntryType
{
    CheckIn = 0,    // Entrata
    CheckOut = 1    // Uscita
}
