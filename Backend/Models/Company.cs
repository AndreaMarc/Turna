using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

/// <summary>
/// Entità Company - Rappresenta un'azienda registrata sulla piattaforma
/// </summary>
[Table("Companies")]
public class Company
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public CompanyType Type { get; set; }

    [Required]
    public int OwnerId { get; set; }

    [MaxLength(50)]
    public string? VatNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string Country { get; set; } = "Italy";

    public SubscriptionPlan SubscriptionPlan { get; set; } = SubscriptionPlan.Free;

    public DateTime? SubscriptionExpiresAt { get; set; }

    /// <summary>
    /// Codice univoco dell'azienda per iscrizione clienti al programma fedelta' (es. "BAR-ROMA-01")
    /// </summary>
    [MaxLength(20)]
    public string? TenantCode { get; set; }

    /// <summary>
    /// Se il programma fedelta' e' attivo per questa azienda
    /// </summary>
    public bool LoyaltyEnabled { get; set; } = false;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("OwnerId")]
    public virtual User Owner { get; set; } = null!;

    public virtual ICollection<Site> Sites { get; set; } = new List<Site>();

    public virtual ICollection<User> Employees { get; set; } = new List<User>();
}

/// <summary>
/// Tipo di azienda
/// </summary>
public enum CompanyType
{
    Restaurant = 0,
    Bar = 1,
    Hotel = 2,
    Cafe = 3,
    Other = 99
}

/// <summary>
/// Piano di abbonamento
/// </summary>
public enum SubscriptionPlan
{
    Free = 0,
    Basic = 1,
    Premium = 2,
    Enterprise = 3
}
