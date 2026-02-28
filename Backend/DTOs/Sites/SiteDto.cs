using System.ComponentModel.DataAnnotations;

namespace Turna.Backend.DTOs.Sites;

/// <summary>
/// DTO per la risposta con informazioni sulla sede
/// </summary>
public class SiteDto
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string? PostalCode { get; set; }
    public string? PhoneNumber { get; set; }
    public int? ManagerId { get; set; }
    public string? ManagerName { get; set; }
    public string? OpeningHours { get; set; }
    public bool IsActive { get; set; }
    public int EmployeeCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO per creare una nuova sede (solo Owner/SuperAdmin)
/// </summary>
public class CreateSiteDto
{
    [Required(ErrorMessage = "Company ID obbligatorio")]
    public int CompanyId { get; set; }

    [Required(ErrorMessage = "Nome sede obbligatorio")]
    [MaxLength(255, ErrorMessage = "Il nome non può superare 255 caratteri")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Indirizzo obbligatorio")]
    [MaxLength(500, ErrorMessage = "L'indirizzo non può superare 500 caratteri")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Città obbligatoria")]
    [MaxLength(100, ErrorMessage = "La città non può superare 100 caratteri")]
    public string City { get; set; } = string.Empty;

    [MaxLength(20, ErrorMessage = "Il CAP non può superare 20 caratteri")]
    public string? PostalCode { get; set; }

    [Phone(ErrorMessage = "Numero di telefono non valido")]
    [MaxLength(20, ErrorMessage = "Il telefono non può superare 20 caratteri")]
    public string? PhoneNumber { get; set; }

    public int? ManagerId { get; set; }

    public string? OpeningHours { get; set; }
}

/// <summary>
/// DTO per aggiornare una sede esistente
/// </summary>
public class UpdateSiteDto
{
    [MaxLength(255, ErrorMessage = "Il nome non può superare 255 caratteri")]
    public string? Name { get; set; }

    [MaxLength(500, ErrorMessage = "L'indirizzo non può superare 500 caratteri")]
    public string? Address { get; set; }

    [MaxLength(100, ErrorMessage = "La città non può superare 100 caratteri")]
    public string? City { get; set; }

    [MaxLength(20, ErrorMessage = "Il CAP non può superare 20 caratteri")]
    public string? PostalCode { get; set; }

    [Phone(ErrorMessage = "Numero di telefono non valido")]
    [MaxLength(20, ErrorMessage = "Il telefono non può superare 20 caratteri")]
    public string? PhoneNumber { get; set; }

    public int? ManagerId { get; set; }

    public string? OpeningHours { get; set; }

    public bool? IsActive { get; set; }
}

/// <summary>
/// DTO per filtri ricerca sedi
/// </summary>
public class SiteFilterDto
{
    public int? CompanyId { get; set; }
    public bool? IsActive { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
