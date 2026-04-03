using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

/// <summary>
/// Cliente del programma fedelta' - account unico indipendente dal tenant.
/// Puo' avere loyalty card con piu' aziende tramite CustomerLoyalty.
/// </summary>
public class Customer
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;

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

    // Navigation
    public ICollection<CustomerLoyalty> LoyaltyCards { get; set; } = new List<CustomerLoyalty>();

    // Computed
    [NotMapped]
    public string FullName => $"{FirstName} {LastName}";
}

/// <summary>
/// Tessera fedelta' di un cliente per una specifica azienda.
/// Un cliente puo' avere tessere con piu' aziende (tenant).
/// </summary>
public class CustomerLoyalty
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CustomerId { get; set; }

    [Required]
    public int CompanyId { get; set; }

    /// <summary>
    /// Codice univoco per QR code (es. "CUST-A1B2C3"), unico per company
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string LoyaltyCode { get; set; } = string.Empty;

    /// <summary>
    /// Saldo punti corrente per questa azienda
    /// </summary>
    public int PointsBalance { get; set; } = 0;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("CustomerId")]
    public Customer Customer { get; set; } = null!;

    [ForeignKey("CompanyId")]
    public Company Company { get; set; } = null!;

    public ICollection<PointsTransaction> Transactions { get; set; } = new List<PointsTransaction>();

    public ICollection<PrizeRedemption> Redemptions { get; set; } = new List<PrizeRedemption>();
}
