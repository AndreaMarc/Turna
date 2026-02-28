using System.ComponentModel.DataAnnotations;
using Turna.Backend.Models;

namespace Turna.Backend.DTOs.Auth;

/// <summary>
/// DTO per richiesta di login
/// </summary>
public class LoginRequest
{
    [Required(ErrorMessage = "Email obbligatoria")]
    [EmailAddress(ErrorMessage = "Formato email non valido")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password obbligatoria")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// DTO per risposta di login
/// </summary>
public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserInfo User { get; set; } = null!;
}

/// <summary>
/// Informazioni utente nella risposta di login
/// </summary>
public class UserInfo
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }  // Changed from string to UserRole enum
    public int? CompanyId { get; set; }
    public int? SiteId { get; set; }
}
