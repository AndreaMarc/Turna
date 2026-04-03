using System.ComponentModel.DataAnnotations;

namespace Turna.Backend.DTOs.Loyalty;

// === AUTH ===

public class CustomerRegisterRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Phone]
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    /// <summary>
    /// Codice tenant dell'azienda a cui iscriversi (es. "BAR-ROMA-01")
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string TenantCode { get; set; } = string.Empty;
}

public class CustomerLoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class CustomerLoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public CustomerInfoDto Customer { get; set; } = null!;
}

public class CustomerInfoDto
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public List<CustomerLoyaltyDto> LoyaltyCards { get; set; } = new();
}

// === LOYALTY CARDS ===

public class CustomerLoyaltyDto
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string LoyaltyCode { get; set; } = string.Empty;
    public int PointsBalance { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AddLoyaltyCardRequest
{
    /// <summary>
    /// Codice tenant dell'azienda da aggiungere
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string TenantCode { get; set; } = string.Empty;
}

// === POINTS ===

public class AssignPointsRequest
{
    [Required]
    public string LoyaltyCode { get; set; } = string.Empty;

    [Required]
    [Range(1, 100000)]
    public int Points { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }
}

public class DeductPointsRequest
{
    [Required]
    public string LoyaltyCode { get; set; } = string.Empty;

    [Required]
    [Range(1, 100000)]
    public int Points { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }
}

public class PointsTransactionDto
{
    public int Id { get; set; }
    public int Points { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ProcessedByName { get; set; }
    public string? SiteName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CustomerLookupDto
{
    public int CustomerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string LoyaltyCode { get; set; } = string.Empty;
    public int PointsBalance { get; set; }
    public int CustomerLoyaltyId { get; set; }
}

// === PRIZES ===

public class PrizeDto
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int PointsCost { get; set; }
    public string? ImageUrl { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePrizeRequest
{
    [Required]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Required]
    [Range(1, 1000000)]
    public int PointsCost { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public int SortOrder { get; set; } = 0;
}

public class UpdatePrizeRequest
{
    [MaxLength(255)]
    public string? Name { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Range(1, 1000000)]
    public int? PointsCost { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public int? SortOrder { get; set; }

    public bool? IsActive { get; set; }
}

public class RedeemPrizeRequest
{
    [Required]
    public int PrizeId { get; set; }

    /// <summary>
    /// CompanyId per identificare quale tessera loyalty usare
    /// </summary>
    [Required]
    public int CompanyId { get; set; }
}

public class PrizeRedemptionDto
{
    public int Id { get; set; }
    public string PrizeName { get; set; } = string.Empty;
    public int PointsSpent { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? SiteName { get; set; }
    public string? ProcessedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
