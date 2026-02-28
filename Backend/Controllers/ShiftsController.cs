using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.Shifts;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

/// <summary>
/// Controller per gestione turni
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class ShiftsController : ControllerBase
{
    private readonly IShiftService _shiftService;
    private readonly ILogger<ShiftsController> _logger;

    public ShiftsController(IShiftService shiftService, ILogger<ShiftsController> logger)
    {
        _shiftService = shiftService;
        _logger = logger;
    }

    /// <summary>
    /// Ottieni lista turni con filtri e paginazione
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ShiftDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetShifts([FromQuery] ShiftFilterDto filter)
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var response = await _shiftService.GetShiftsAsync(filter, userId, userRole);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero turni");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni dettagli turno per ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<ShiftDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetShiftById(int id)
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var shift = await _shiftService.GetShiftByIdAsync(id, userId, userRole);

            if (shift == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Turno con ID {id} non trovato"
                });
            }

            return Ok(new ApiResponse<ShiftDto>
            {
                Success = true,
                Data = shift
            });
        }
        catch (UnauthorizedException ex)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero turno {ShiftId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Crea nuovo turno
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Owner,Manager")]
    [ProducesResponseType(typeof(ApiResponse<ShiftDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateShift([FromBody] CreateShiftDto dto)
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
            var shift = await _shiftService.CreateShiftAsync(dto, userId);

            return CreatedAtAction(
                nameof(GetShiftById),
                new { id = shift.Id },
                new ApiResponse<ShiftDto>
                {
                    Success = true,
                    Data = shift,
                    Message = "Turno creato con successo"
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
            _logger.LogError(ex, "Errore nella creazione turno");
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    /// <summary>
    /// Aggiorna turno esistente
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "SuperAdmin,Owner,Manager")]
    [ProducesResponseType(typeof(ApiResponse<ShiftDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateShift(int id, [FromBody] UpdateShiftDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var shift = await _shiftService.UpdateShiftAsync(id, dto, userId);

            if (shift == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Turno con ID {id} non trovato"
                });
            }

            return Ok(new ApiResponse<ShiftDto>
            {
                Success = true,
                Data = shift,
                Message = "Turno aggiornato con successo"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nell'aggiornamento turno {ShiftId}", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    /// <summary>
    /// Cancella turno (imposta status a Cancelled)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "SuperAdmin,Owner,Manager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteShift(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var deleted = await _shiftService.DeleteShiftAsync(id, userId);

            if (!deleted)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Turno con ID {id} non trovato"
                });
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella cancellazione turno {ShiftId}", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    /// <summary>
    /// Clock in - Inizia turno
    /// </summary>
    [HttpPost("{id}/clock-in")]
    [Authorize(Roles = "Employee")]
    [ProducesResponseType(typeof(ApiResponse<ShiftDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ClockIn(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var shift = await _shiftService.ClockInAsync(id, userId);

            return Ok(new ApiResponse<ShiftDto>
            {
                Success = true,
                Data = shift,
                Message = "Clock in effettuato con successo"
            });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (UnauthorizedException ex)
        {
            return Forbid();
        }
        catch (BusinessException ex)
        {
            return BadRequest(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel clock in per turno {ShiftId}", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    /// <summary>
    /// Clock out - Termina turno
    /// </summary>
    [HttpPost("{id}/clock-out")]
    [Authorize(Roles = "Employee")]
    [ProducesResponseType(typeof(ApiResponse<ShiftDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ClockOut(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var shift = await _shiftService.ClockOutAsync(id, userId);

            return Ok(new ApiResponse<ShiftDto>
            {
                Success = true,
                Data = shift,
                Message = $"Clock out effettuato. Ore lavorate: {shift.HoursWorked:F2}"
            });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (UnauthorizedException ex)
        {
            return Forbid();
        }
        catch (BusinessException ex)
        {
            return BadRequest(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel clock out per turno {ShiftId}", id);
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
