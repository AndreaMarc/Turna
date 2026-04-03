using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.Loyalty;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

/// <summary>
/// Controller per autenticazione e gestione clienti loyalty
/// </summary>
[ApiController]
[Route("api/customer/auth")]
[Produces("application/json")]
public class CustomerAuthController : ControllerBase
{
    private readonly ICustomerAuthService _customerAuthService;
    private readonly ILogger<CustomerAuthController> _logger;

    public CustomerAuthController(
        ICustomerAuthService customerAuthService,
        ILogger<CustomerAuthController> logger)
    {
        _customerAuthService = customerAuthService;
        _logger = logger;
    }

    /// <summary>
    /// Registrazione nuovo cliente
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<CustomerLoginResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] CustomerRegisterRequest request)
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

            var response = await _customerAuthService.RegisterAsync(request);

            return CreatedAtAction(
                nameof(GetMe),
                null,
                new ApiResponse<CustomerLoginResponse>
                {
                    Success = true,
                    Data = response,
                    Message = "Registrazione completata con successo"
                });
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflitto durante la registrazione cliente: {Message}", ex.Message);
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
            _logger.LogError(ex, "Errore durante la registrazione cliente");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Login cliente
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<CustomerLoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] CustomerLoginRequest request)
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

            var response = await _customerAuthService.LoginAsync(request);

            return Ok(new ApiResponse<CustomerLoginResponse>
            {
                Success = true,
                Data = response,
                Message = "Login effettuato con successo"
            });
        }
        catch (UnauthorizedException ex)
        {
            _logger.LogWarning("Tentativo di login cliente non autorizzato: {Message}", ex.Message);
            return Unauthorized(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore durante il login cliente");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni informazioni cliente corrente
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<CustomerInfoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMe()
    {
        try
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Customer")
            {
                return Unauthorized(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Accesso riservato ai clienti"
                });
            }

            var customerId = GetCurrentCustomerId();
            var customer = await _customerAuthService.GetCurrentCustomerAsync(customerId);

            if (customer == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Cliente non trovato"
                });
            }

            return Ok(new ApiResponse<CustomerInfoDto>
            {
                Success = true,
                Data = customer
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero informazioni cliente");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Aggiungi una nuova tessera loyalty per un'azienda
    /// </summary>
    [HttpPost("loyalty-cards")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<CustomerLoyaltyDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> AddLoyaltyCard([FromBody] AddLoyaltyCardRequest request)
    {
        try
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Customer")
            {
                return Unauthorized(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Accesso riservato ai clienti"
                });
            }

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

            var customerId = GetCurrentCustomerId();
            var loyaltyCard = await _customerAuthService.AddLoyaltyCardAsync(customerId, request);

            return StatusCode(StatusCodes.Status201Created, new ApiResponse<CustomerLoyaltyDto>
            {
                Success = true,
                Data = loyaltyCard,
                Message = "Tessera loyalty aggiunta con successo"
            });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (ConflictException ex)
        {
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
            _logger.LogError(ex, "Errore durante l'aggiunta tessera loyalty");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    private int GetCurrentCustomerId()
    {
        return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
    }
}
