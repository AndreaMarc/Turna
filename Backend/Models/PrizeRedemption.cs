using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Turna.Backend.Models;

public enum RedemptionStatus
{
    Pending = 0,
    Completed = 1,
    Cancelled = 2
}

/// <summary>
/// Riscatto di un premio da parte di un cliente
/// </summary>
public class PrizeRedemption
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CustomerLoyaltyId { get; set; }

    [Required]
    public int PrizeId { get; set; }

    [Required]
    public int PointsSpent { get; set; }

    public int? SiteId { get; set; }

    /// <summary>
    /// Dipendente che ha processato il riscatto
    /// </summary>
    public int? ProcessedByUserId { get; set; }

    [Required]
    public RedemptionStatus Status { get; set; } = RedemptionStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    // Navigation
    [ForeignKey("CustomerLoyaltyId")]
    public CustomerLoyalty CustomerLoyalty { get; set; } = null!;

    [ForeignKey("PrizeId")]
    public Prize Prize { get; set; } = null!;

    [ForeignKey("SiteId")]
    public Site? Site { get; set; }

    [ForeignKey("ProcessedByUserId")]
    public User? ProcessedByUser { get; set; }

    public PointsTransaction? Transaction { get; set; }
}
