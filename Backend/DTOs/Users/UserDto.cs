using System.ComponentModel.DataAnnotations;
using Turna.Backend.Models;

namespace Turna.Backend.DTOs.Users;

/// <summary>
/// DTO per la risposta con informazioni sull'utente
/// </summary>
public class UserDto
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public UserRole Role { get; set; }  // Changed from string to UserRole enum
    public int? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public int? SiteId { get; set; }
    public string? SiteName { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO per creare un nuovo utente (solo Manager/Owner/SuperAdmin)
/// </summary>
public class CreateUserDto
{
    [Required(ErrorMessage = "Email obbligatoria")]
    [EmailAddress(ErrorMessage = "Email non valida")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password obbligatoria")]
    [MinLength(8, ErrorMessage = "La password deve essere almeno 8 caratteri")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nome obbligatorio")]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Cognome obbligatorio")]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Numero di telefono non valido")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Ruolo obbligatorio")]
    public UserRole Role { get; set; }

    public int? CompanyId { get; set; }

    public int? SiteId { get; set; }
}

/// <summary>
/// DTO per aggiornare un utente esistente
/// </summary>
public class UpdateUserDto
{
    [EmailAddress(ErrorMessage = "Email non valida")]
    public string? Email { get; set; }

    [MaxLength(100)]
    public string? FirstName { get; set; }

    [MaxLength(100)]
    public string? LastName { get; set; }

    [Phone(ErrorMessage = "Numero di telefono non valido")]
    public string? PhoneNumber { get; set; }

    public UserRole? Role { get; set; }

    public int? CompanyId { get; set; }

    public int? SiteId { get; set; }

    public bool? IsActive { get; set; }
}

/// <summary>
/// DTO per filtri ricerca utenti
/// </summary>
public class UserFilterDto
{
    public UserRole? Role { get; set; }
    public int? CompanyId { get; set; }
    public int? SiteId { get; set; }
    public bool? IsActive { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
