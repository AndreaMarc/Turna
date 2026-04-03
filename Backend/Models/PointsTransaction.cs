using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

public enum TransactionType
{
    Earned = 0,
    Redeemed = 1,
    ManualAdjust = 2,
    Expired = 3
}

/// <summary>
/// Registro di ogni operazione punti (assegnazione, riscatto, correzione)
/// </summary>
public class PointsTransaction
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CustomerLoyaltyId { get; set; }

    public int? SiteId { get; set; }

    /// <summary>
    /// Punti della transazione (positivo = guadagnati, negativo = spesi/rimossi)
    /// </summary>
    [Required]
    public int Points { get; set; }

    [Required]
    public TransactionType Type { get; set; }

    /// <summary>
    /// Descrizione dell'operazione (es. "Acquisto caffe'", "Premio: Sconto 10%")
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Dipendente che ha processato la transazione (null se automatica)
    /// </summary>
    public int? ProcessedByUserId { get; set; }

    /// <summary>
    /// Riferimento al premio riscattato (se tipo = Redeemed)
    /// </summary>
    public int? PrizeRedemptionId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("CustomerLoyaltyId")]
    public CustomerLoyalty CustomerLoyalty { get; set; } = null!;

    [ForeignKey("SiteId")]
    public Site? Site { get; set; }

    [ForeignKey("ProcessedByUserId")]
    public User? ProcessedByUser { get; set; }

    [ForeignKey("PrizeRedemptionId")]
    public PrizeRedemption? PrizeRedemption { get; set; }
}
