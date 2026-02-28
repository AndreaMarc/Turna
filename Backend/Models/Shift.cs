using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

/// <summary>
/// Entità Shift - Rappresenta un turno di lavoro
/// </summary>
[Table("Shifts")]
public class Shift
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int SiteId { get; set; }

    public int? EmployeeId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Role { get; set; } = string.Empty;

    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }

    public ShiftStatus Status { get; set; } = ShiftStatus.Scheduled;

    [Column(TypeName = "text")]
    public string? Notes { get; set; }

    /// <summary>
    /// Orario effettivo di inizio (clock in)
    /// </summary>
    public DateTime? ActualStartTime { get; set; }

    /// <summary>
    /// Orario effettivo di fine (clock out)
    /// </summary>
    public DateTime? ActualEndTime { get; set; }

    [Required]
    public int CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("SiteId")]
    public virtual Site Site { get; set; } = null!;

    [ForeignKey("EmployeeId")]
    public virtual User? Employee { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User Creator { get; set; } = null!;

    public virtual ICollection<ShiftRequest> ShiftRequests { get; set; } = new List<ShiftRequest>();

    // Computed properties
    [NotMapped]
    public TimeSpan PlannedDuration => EndTime - StartTime;

    [NotMapped]
    public TimeSpan? ActualDuration =>
        ActualStartTime.HasValue && ActualEndTime.HasValue
            ? ActualEndTime.Value - ActualStartTime.Value
            : null;

    [NotMapped]
    public double? HoursWorked => ActualDuration?.TotalHours;
}

/// <summary>
/// Stato del turno
/// </summary>
public enum ShiftStatus
{
    Scheduled = 0,      // Pianificato
    InProgress = 1,     // In corso
    Completed = 2,      // Completato
    Cancelled = 3,      // Cancellato
    NoShow = 4          // Dipendente non si è presentato
}
