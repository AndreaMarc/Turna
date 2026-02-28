using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

/// <summary>
/// Entità User - Rappresenta tutti gli utenti del sistema
/// </summary>
[Table("Users")]
public class User
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(255)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    public int? CompanyId { get; set; }

    public int? SiteId { get; set; }

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("CompanyId")]
    public virtual Company? Company { get; set; }

    [ForeignKey("SiteId")]
    public virtual Site? Site { get; set; }

    public virtual ICollection<Shift> AssignedShifts { get; set; } = new List<Shift>();

    public virtual ICollection<Shift> CreatedShifts { get; set; } = new List<Shift>();

    public virtual ICollection<ShiftRequest> ShiftRequests { get; set; } = new List<ShiftRequest>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<Availability> Availabilities { get; set; } = new List<Availability>();

    // Computed property
    [NotMapped]
    public string FullName => $"{FirstName} {LastName}";
}

/// <summary>
/// Enum per i ruoli utente
/// </summary>
public enum UserRole
{
    SuperAdmin = 0,
    Owner = 1,
    Manager = 2,
    Employee = 3
}
