using System.ComponentModel.DataAnnotations;
using Turna.Backend.Models;

namespace Turna.Backend.DTOs.Auth;

/// <summary>
/// DTO per richiesta di registrazione utente
/// </summary>
public class RegisterRequest
{
    [Required(ErrorMessage = "Email obbligatoria")]
    [EmailAddress(ErrorMessage = "Formato email non valido")]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password obbligatoria")]
    [MinLength(8, ErrorMessage = "La password deve essere almeno 8 caratteri")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$",
        ErrorMessage = "La password deve contenere almeno una maiuscola, una minuscola, un numero e un carattere speciale")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nome obbligatorio")]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Cognome obbligatorio")]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Formato numero di telefono non valido")]
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Ruolo obbligatorio")]
    public UserRole Role { get; set; }

    public int? CompanyId { get; set; }

    public int? SiteId { get; set; }
}
