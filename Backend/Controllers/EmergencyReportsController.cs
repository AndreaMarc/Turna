using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.EmergencyReports;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

/// <summary>
/// Controller per gestione segnalazioni urgenze/imprevisti
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class EmergencyReportsController : ControllerBase
{
    private readonly IEmergencyReportService _emergencyReportService;
    private readonly ILogger<EmergencyReportsController> _logger;

    public EmergencyReportsController(
        IEmergencyReportService emergencyReportService,
        ILogger<EmergencyReportsController> logger)
    {
        _emergencyReportService = emergencyReportService;
        _logger = logger;
    }

    /// <summary>
    /// Ottieni lista segnalazioni con filtri e paginazione
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<EmergencyReportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEmergencyReports([FromQuery] EmergencyReportFilterDto filter)
    {
        try
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();
            var response = await _emergencyReportService.GetEmergencyReportsAsync(filter, userId, userRole);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero segnalazioni");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni dettagli segnalazione per ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<EmergencyReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEmergencyReportById(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();
            var report = await _emergencyReportService.GetEmergencyReportByIdAsync(id, userId, userRole);

            if (report == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Segnalazione con ID {id} non trovata"
                });
            }

            return Ok(new ApiResponse<EmergencyReportDto>
            {
                Success = true,
                Data = report
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero segnalazione {ReportId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Crea nuova segnalazione (dipendenti)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<EmergencyReportDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateEmergencyReport([FromBody] CreateEmergencyReportDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Dati non validi"
                });
            }

            var userId = GetCurrentUserId();
            var report = await _emergencyReportService.CreateEmergencyReportAsync(dto, userId);

            return CreatedAtAction(
                nameof(GetEmergencyReportById),
                new { id = report.Id },
                new ApiResponse<EmergencyReportDto>
                {
                    Success = true,
                    Data = report,
                    Message = "Segnalazione creata con successo"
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
        catch (NotFoundException ex)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella creazione segnalazione");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Aggiorna stato segnalazione (manager/owner)
    /// </summary>
    [HttpPut("{id}/status")]
    [ProducesResponseType(typeof(ApiResponse<EmergencyReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateEmergencyReportStatusDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Dati non validi"
                });
            }

            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();
            var report = await _emergencyReportService.UpdateStatusAsync(id, dto, userId, userRole);

            return Ok(new ApiResponse<EmergencyReportDto>
            {
                Success = true,
                Data = report,
                Message = "Stato segnalazione aggiornato con successo"
            });
        }
        catch (BusinessException ex)
        {
            return StatusCode(403, new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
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
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nell'aggiornamento stato segnalazione {ReportId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Elimina segnalazione
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteEmergencyReport(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();
            var deleted = await _emergencyReportService.DeleteEmergencyReportAsync(id, userId, userRole);

            if (!deleted)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Segnalazione con ID {id} non trovata"
                });
            }

            return NoContent();
        }
        catch (BusinessException ex)
        {
            return StatusCode(403, new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nell'eliminazione segnalazione {ReportId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.Parse(userIdClaim!);
    }

    private UserRole GetCurrentUserRole()
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;
        return Enum.Parse<UserRole>(roleClaim!);
    }
}
