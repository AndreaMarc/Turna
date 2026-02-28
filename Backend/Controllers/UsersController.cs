using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.Users;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

/// <summary>
/// Controller per gestione utenti
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin,Owner,Manager")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IUserService userService, ILogger<UsersController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    /// <summary>
    /// Ottieni lista utenti con filtri e paginazione
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<UserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers([FromQuery] UserFilterDto filter)
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var response = await _userService.GetUsersAsync(filter, userId, userRole);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero utenti");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni dettagli utente per ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(int id)
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var user = await _userService.GetUserByIdAsync(id, userId, userRole);

            if (user == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Utente con ID {id} non trovato"
                });
            }

            return Ok(new ApiResponse<UserDto>
            {
                Success = true,
                Data = user
            });
        }
        catch (UnauthorizedException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero utente {UserId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Crea nuovo utente
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Dati non validi",
                    Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToArray()
                });
            }

            var userId = GetCurrentUserId();
            var user = await _userService.CreateUserAsync(dto, userId);

            return CreatedAtAction(
                nameof(GetUserById),
                new { id = user.Id },
                new ApiResponse<UserDto>
                {
                    Success = true,
                    Data = user,
                    Message = "Utente creato con successo"
                });
        }
        catch (ConflictException ex)
        {
            return Conflict(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella creazione utente");
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    /// <summary>
    /// Aggiorna utente esistente
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var user = await _userService.UpdateUserAsync(id, dto, userId);

            if (user == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Utente con ID {id} non trovato"
                });
            }

            return Ok(new ApiResponse<UserDto>
            {
                Success = true,
                Data = user,
                Message = "Utente aggiornato con successo"
            });
        }
        catch (ConflictException ex)
        {
            return Conflict(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nell'aggiornamento utente {UserId}", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    /// <summary>
    /// Disattiva utente
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateUser(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var deactivated = await _userService.DeactivateUserAsync(id, userId);

            if (!deactivated)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Utente con ID {id} non trovato"
                });
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella disattivazione utente {UserId}", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.Parse(userIdClaim!);
    }

    private (int userId, UserRole userRole) GetCurrentUserInfo()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;

        var userId = int.Parse(userIdClaim!);
        var userRole = Enum.Parse<UserRole>(roleClaim!);

        return (userId, userRole);
    }
}
