using System.ComponentModel.DataAnnotations;
using Turna.Backend.Models;

namespace Turna.Backend.DTOs.Companies;

public class CompanyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int OwnerId { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public string? VatNumber { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string Country { get; set; } = string.Empty;
    public string SubscriptionPlan { get; set; } = string.Empty;
    public DateTime? SubscriptionExpiresAt { get; set; }
    public string? TenantCode { get; set; }
    public bool LoyaltyEnabled { get; set; }
    public bool IsActive { get; set; }
    public int SiteCount { get; set; }
    public int EmployeeCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateCompanyDto
{
    [Required]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public CompanyType Type { get; set; }

    [MaxLength(50)]
    public string? VatNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string Country { get; set; } = "Italy";

    public SubscriptionPlan SubscriptionPlan { get; set; } = SubscriptionPlan.Free;

    [MaxLength(20)]
    public string? TenantCode { get; set; }

    public bool LoyaltyEnabled { get; set; } = false;

    // Owner da creare insieme alla company
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string OwnerEmail { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string OwnerFirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string OwnerLastName { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string OwnerPassword { get; set; } = string.Empty;
}

public class UpdateCompanyDto
{
    [MaxLength(255)]
    public string? Name { get; set; }

    public CompanyType? Type { get; set; }

    [MaxLength(50)]
    public string? VatNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    public SubscriptionPlan? SubscriptionPlan { get; set; }

    [MaxLength(20)]
    public string? TenantCode { get; set; }

    public bool? LoyaltyEnabled { get; set; }

    public bool? IsActive { get; set; }
}

public class CompanyFilterDto
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }
    public CompanyType? Type { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
