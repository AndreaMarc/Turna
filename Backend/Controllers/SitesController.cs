using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.Sites;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

/// <summary>
/// Controller per gestione sedi
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin,Owner,Manager")]
[Produces("application/json")]
public class SitesController : ControllerBase
{
    private readonly ISiteService _siteService;
    private readonly ILogger<SitesController> _logger;

    public SitesController(ISiteService siteService, ILogger<SitesController> logger)
    {
        _siteService = siteService;
        _logger = logger;
    }

    /// <summary>
    /// Ottieni lista sedi con filtri e paginazione
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<SiteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSites([FromQuery] SiteFilterDto filter)
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var response = await _siteService.GetSitesAsync(filter, userId, userRole);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero sedi");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni dettagli sede per ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<SiteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSiteById(int id)
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var site = await _siteService.GetSiteByIdAsync(id, userId, userRole);

            if (site == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Sede con ID {id} non trovata"
                });
            }

            return Ok(new ApiResponse<SiteDto>
            {
                Success = true,
                Data = site
            });
        }
        catch (UnauthorizedException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero sede {SiteId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Crea nuova sede (solo Owner/SuperAdmin)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Owner")]
    [ProducesResponseType(typeof(ApiResponse<SiteDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateSite([FromBody] CreateSiteDto dto)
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

            var (userId, userRole) = GetCurrentUserInfo();
            var site = await _siteService.CreateSiteAsync(dto, userId, userRole);

            return CreatedAtAction(
                nameof(GetSiteById),
                new { id = site.Id },
                new ApiResponse<SiteDto>
                {
                    Success = true,
                    Data = site,
                    Message = "Sede creata con successo"
                });
        }
        catch (UnauthorizedException ex)
        {
            return Forbid();
        }
        catch (BadRequestException ex)
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella creazione sede");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Aggiorna sede esistente (solo Owner/SuperAdmin)
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "SuperAdmin,Owner")]
    [ProducesResponseType(typeof(ApiResponse<SiteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSite(int id, [FromBody] UpdateSiteDto dto)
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

            var (userId, userRole) = GetCurrentUserInfo();
            var site = await _siteService.UpdateSiteAsync(id, dto, userId, userRole);

            if (site == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Sede con ID {id} non trovata"
                });
            }

            return Ok(new ApiResponse<SiteDto>
            {
                Success = true,
                Data = site,
                Message = "Sede aggiornata con successo"
            });
        }
        catch (UnauthorizedException ex)
        {
            return Forbid();
        }
        catch (BadRequestException ex)
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nell'aggiornamento sede {SiteId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Disattiva sede (solo Owner/SuperAdmin)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "SuperAdmin,Owner")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateSite(int id)
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var deactivated = await _siteService.DeactivateSiteAsync(id, userId, userRole);

            if (!deactivated)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Sede con ID {id} non trovata"
                });
            }

            return NoContent();
        }
        catch (UnauthorizedException ex)
        {
            return Forbid();
        }
        catch (BadRequestException ex)
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella disattivazione sede {SiteId}", id);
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

    private (int userId, UserRole userRole) GetCurrentUserInfo()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;

        var userId = int.Parse(userIdClaim!);
        var userRole = Enum.Parse<UserRole>(roleClaim!);

        return (userId, userRole);
    }
}
