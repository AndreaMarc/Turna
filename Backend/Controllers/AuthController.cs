using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.Auth;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

/// <summary>
/// Controller per autenticazione e registrazione
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthService authService,
        ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Login utente
    /// </summary>
    /// <param name="request">Credenziali di login</param>
    /// <returns>Token JWT e informazioni utente</returns>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Dati non validi",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToArray()
                });
            }

            var response = await _authService.LoginAsync(request);

            return Ok(new ApiResponse<LoginResponse>
            {
                Success = true,
                Data = response,
                Message = "Login effettuato con successo"
            });
        }
        catch (UnauthorizedException ex)
        {
            _logger.LogWarning("Tentativo di login non autorizzato: {Message}", ex.Message);
            return Unauthorized(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore durante il login");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Registrazione nuovo utente
    /// </summary>
    /// <param name="request">Dati di registrazione</param>
    /// <returns>Token JWT e informazioni utente</returns>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Dati non validi",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToArray()
                });
            }

            var response = await _authService.RegisterAsync(request);

            return CreatedAtAction(
                nameof(GetCurrentUser),
                null,
                new ApiResponse<LoginResponse>
                {
                    Success = true,
                    Data = response,
                    Message = "Registrazione completata con successo"
                });
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflitto durante la registrazione: {Message}", ex.Message);
            return Conflict(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore durante la registrazione");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni informazioni utente corrente
    /// </summary>
    /// <returns>Informazioni utente autenticato</returns>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<UserInfo>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUser()
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Token non valido"
                });
            }

            var user = await _authService.GetCurrentUserAsync(userId);

            if (user == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Utente non trovato"
                });
            }

            return Ok(new ApiResponse<UserInfo>
            {
                Success = true,
                Data = new UserInfo
                {
                    Id = user.Id,
                    Email = user.Email,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    FullName = user.FullName,
                    Role = user.Role,
                    CompanyId = user.CompanyId,
                    SiteId = user.SiteId
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero utente corrente");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Test endpoint (non autenticato)
    /// </summary>
    [HttpGet("test")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public IActionResult Test()
    {
        return Ok(new ApiResponse<object>
        {
            Success = true,
            Message = "API Auth funzionante",
            Data = new
            {
                ServerTime = DateTime.UtcNow,
                Version = "1.0.0"
            }
        });
    }
}
