using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.Loyalty;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

/// <summary>
/// Controller per gestione catalogo premi
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class PrizesController : ControllerBase
{
    private readonly IPrizeService _prizeService;
    private readonly ILogger<PrizesController> _logger;

    public PrizesController(
        IPrizeService prizeService,
        ILogger<PrizesController> logger)
    {
        _prizeService = prizeService;
        _logger = logger;
    }

    // ========================
    // CUSTOMER ENDPOINTS
    // ========================

    /// <summary>
    /// Ottieni il catalogo premi attivi di un'azienda
    /// </summary>
    [HttpGet("{companyId}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<List<PrizeDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPrizes(int companyId)
    {
        try
        {
            var prizes = await _prizeService.GetPrizesAsync(companyId);

            return Ok(new ApiResponse<List<PrizeDto>>
            {
                Success = true,
                Data = prizes
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore durante il recupero premi per azienda {CompanyId}", companyId);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    // ========================
    // OWNER ENDPOINTS
    // ========================

    /// <summary>
    /// Crea un nuovo premio
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Owner")]
    [ProducesResponseType(typeof(ApiResponse<PrizeDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreatePrize([FromBody] CreatePrizeRequest request)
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

            var companyId = GetCompanyId();
            var prize = await _prizeService.CreatePrizeAsync(request, companyId);

            return CreatedAtAction(
                nameof(GetPrizes),
                new { companyId },
                new ApiResponse<PrizeDto>
                {
                    Success = true,
                    Data = prize,
                    Message = "Premio creato con successo"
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
            _logger.LogError(ex, "Errore durante la creazione del premio");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Aggiorna un premio esistente
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "SuperAdmin,Owner")]
    [ProducesResponseType(typeof(ApiResponse<PrizeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePrize(int id, [FromBody] UpdatePrizeRequest request)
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

            var companyId = GetCompanyId();
            var prize = await _prizeService.UpdatePrizeAsync(id, request, companyId);

            return Ok(new ApiResponse<PrizeDto>
            {
                Success = true,
                Data = prize,
                Message = "Premio aggiornato con successo"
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
            _logger.LogError(ex, "Errore durante l'aggiornamento del premio {PrizeId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Elimina un premio
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "SuperAdmin,Owner")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePrize(int id)
    {
        try
        {
            var companyId = GetCompanyId();
            await _prizeService.DeletePrizeAsync(id, companyId);

            return NoContent();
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
            _logger.LogError(ex, "Errore durante l'eliminazione del premio {PrizeId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    private int GetCompanyId()
    {
        var claim = User.FindFirst("CompanyId")?.Value;
        return int.Parse(claim!);
    }
}
