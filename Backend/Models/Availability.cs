using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

/// <summary>
/// Entità Availability - Disponibilità settimanali dei dipendenti
/// </summary>
[Table("Availabilities")]
public class Availability
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int EmployeeId { get; set; }

    /// <summary>
    /// Giorno della settimana (0=Domenica, 1=Lunedì, ..., 6=Sabato)
    /// </summary>
    [Required]
    [Range(0, 6)]
    public int DayOfWeek { get; set; }

    [Required]
    [Column(TypeName = "time")]
    public TimeSpan StartTime { get; set; }

    [Required]
    [Column(TypeName = "time")]
    public TimeSpan EndTime { get; set; }

    /// <summary>
    /// TRUE se disponibile, FALSE se indisponibile in questa fascia oraria
    /// </summary>
    public bool IsAvailable { get; set; } = true;

    [MaxLength(255)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("EmployeeId")]
    public virtual User Employee { get; set; } = null!;

    // Computed property
    [NotMapped]
    public string DayName => DayOfWeek switch
    {
        0 => "Domenica",
        1 => "Lunedì",
        2 => "Martedì",
        3 => "Mercoledì",
        4 => "Giovedì",
        5 => "Venerdì",
        6 => "Sabato",
        _ => "Sconosciuto"
    };
}
