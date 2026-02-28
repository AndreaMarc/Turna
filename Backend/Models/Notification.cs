using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

/// <summary>
/// Entità Notification - Sistema di notifiche per gli utenti
/// </summary>
[Table("Notifications")]
public class Notification
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int UserId { get; set; }

    [Required]
    public NotificationType Type { get; set; }

    [Required]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "text")]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Tipo di entità correlata (es. "Shift", "ShiftRequest")
    /// </summary>
    [MaxLength(50)]
    public string? RelatedEntityType { get; set; }

    /// <summary>
    /// ID dell'entità correlata
    /// </summary>
    public int? RelatedEntityId { get; set; }

    public bool IsRead { get; set; } = false;

    public DateTime? ReadAt { get; set; }

    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("UserId")]
    public virtual User User { get; set; } = null!;
}

/// <summary>
/// Tipo di notifica
/// </summary>
public enum NotificationType
{
    ShiftAssigned = 0,      // Turno assegnato
    ShiftChanged = 1,       // Turno modificato
    ShiftCancelled = 2,     // Turno cancellato
    RequestApproved = 3,    // Richiesta approvata
    RequestRejected = 4,    // Richiesta rifiutata
    SwapRequest = 5,        // Richiesta scambio turno
    Reminder = 6,           // Promemoria turno
    Announcement = 7,       // Annuncio aziendale
    EmergencyReport = 8     // Segnalazione urgenza
}
