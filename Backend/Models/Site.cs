using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

/// <summary>
/// Entità Site - Rappresenta una sede/punto vendita di un'azienda
/// </summary>
[Table("Sites")]
public class Site
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CompanyId { get; set; }

    [Required]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? PostalCode { get; set; }

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    public int? ManagerId { get; set; }

    /// <summary>
    /// Orari di apertura in formato JSON
    /// Esempio: {"monday": {"open": "08:00", "close": "22:00"}, ...}
    /// </summary>
    [Column(TypeName = "json")]
    public string? OpeningHours { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("CompanyId")]
    public virtual Company Company { get; set; } = null!;

    [ForeignKey("ManagerId")]
    public virtual User? Manager { get; set; }

    public virtual ICollection<User> Employees { get; set; } = new List<User>();

    public virtual ICollection<Shift> Shifts { get; set; } = new List<Shift>();
}
