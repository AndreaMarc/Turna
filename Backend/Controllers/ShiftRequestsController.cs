using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.ShiftRequests;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

/// <summary>
/// Controller per gestione richieste turno
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class ShiftRequestsController : ControllerBase
{
    private readonly IShiftRequestService _shiftRequestService;
    private readonly ILogger<ShiftRequestsController> _logger;

    public ShiftRequestsController(
        IShiftRequestService shiftRequestService,
        ILogger<ShiftRequestsController> logger)
    {
        _shiftRequestService = shiftRequestService;
        _logger = logger;
    }

    /// <summary>
    /// Ottieni lista richieste turno con filtri e paginazione
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ShiftRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetShiftRequests([FromQuery] ShiftRequestFilterDto filter)
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var response = await _shiftRequestService.GetShiftRequestsAsync(filter, userId, userRole);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero richieste turno");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni dettagli richiesta turno per ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<ShiftRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetShiftRequestById(int id)
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var request = await _shiftRequestService.GetShiftRequestByIdAsync(id, userId, userRole);

            if (request == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Richiesta con ID {id} non trovata"
                });
            }

            return Ok(new ApiResponse<ShiftRequestDto>
            {
                Success = true,
                Data = request
            });
        }
        catch (UnauthorizedException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero richiesta {RequestId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Crea nuova richiesta turno
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Employee")]
    [ProducesResponseType(typeof(ApiResponse<ShiftRequestDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateShiftRequest([FromBody] CreateShiftRequestDto dto)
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
            var request = await _shiftRequestService.CreateShiftRequestAsync(dto, userId);

            return CreatedAtAction(
                nameof(GetShiftRequestById),
                new { id = request.Id },
                new ApiResponse<ShiftRequestDto>
                {
                    Success = true,
                    Data = request,
                    Message = "Richiesta creata con successo"
                });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella creazione richiesta");
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    /// <summary>
    /// Approva o rifiuta richiesta turno
    /// </summary>
    [HttpPost("{id}/review")]
    [Authorize(Roles = "SuperAdmin,Owner,Manager")]
    [ProducesResponseType(typeof(ApiResponse<ShiftRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReviewShiftRequest(int id, [FromBody] ReviewShiftRequestDto dto)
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
            var request = await _shiftRequestService.ReviewShiftRequestAsync(id, dto, userId);

            return Ok(new ApiResponse<ShiftRequestDto>
            {
                Success = true,
                Data = request,
                Message = dto.Approved ? "Richiesta approvata con successo" : "Richiesta rifiutata"
            });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella revisione richiesta {RequestId}", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    /// <summary>
    /// Cancella richiesta turno (solo se in stato Pending)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Employee")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelShiftRequest(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var cancelled = await _shiftRequestService.CancelShiftRequestAsync(id, userId);

            if (!cancelled)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Richiesta con ID {id} non trovata"
                });
            }

            return NoContent();
        }
        catch (UnauthorizedException)
        {
            return Forbid();
        }
        catch (BusinessException ex)
        {
            return BadRequest(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella cancellazione richiesta {RequestId}", id);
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
