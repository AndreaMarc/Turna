using Turna.Backend.DTOs.SiteStatus;
using Turna.Backend.Models;
using Turna.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Turna.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SiteStatusController : ControllerBase
{
    private readonly ISiteStatusService _siteStatusService;

    public SiteStatusController(ISiteStatusService siteStatusService)
    {
        _siteStatusService = siteStatusService;
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.Parse(userIdClaim ?? "0");
    }

    private int? GetCurrentUserCompanyId()
    {
        var companyIdClaim = User.FindFirst("CompanyId")?.Value;
        return string.IsNullOrEmpty(companyIdClaim) ? null : int.Parse(companyIdClaim);
    }

    /// <summary>
    /// Ottiene lo stato corrente di una sede specifica
    /// </summary>
    [HttpGet("{siteId}")]
    public async Task<ActionResult<SiteStatusDto>> GetSiteStatus(int siteId)
    {
        try
        {
            var status = await _siteStatusService.GetSiteStatusAsync(siteId);
            if (status == null)
            {
                return NotFound(new { message = "Stato della sede non trovato" });
            }
            return Ok(status);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Ottiene la panoramica di tutte le sedi con dipendenti attivi
    /// </summary>
    [HttpGet("overview")]
    public async Task<ActionResult<List<SiteOverviewDto>>> GetSitesOverview()
    {
        try
        {
            var companyId = GetCurrentUserCompanyId();
            var overview = await _siteStatusService.GetAllSitesOverviewAsync(companyId);
            return Ok(overview);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Cambia lo stato di apertura/chiusura di una sede
    /// </summary>
    [HttpPost("{siteId}/change-status")]
    public async Task<ActionResult<SiteStatusDto>> ChangeSiteStatus(int siteId, [FromBody] ChangeSiteStatusDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var status = await _siteStatusService.ChangeSiteStatusAsync(siteId, userId, dto);
            return Ok(status);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Ottiene lo storico delle aperture/chiusure di una sede
    /// </summary>
    [HttpGet("{siteId}/history")]
    public async Task<ActionResult<List<SiteStatusHistoryDto>>> GetSiteStatusHistory(
        int siteId,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null)
    {
        try
        {
            var history = await _siteStatusService.GetSiteStatusHistoryAsync(siteId, from, to);
            return Ok(history);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
