using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.Dashboard;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(IDashboardService dashboardService, ILogger<DashboardController> logger)
    {
        _dashboardService = dashboardService;
        _logger = logger;
    }

    /// <summary>
    /// Ottieni statistiche dashboard per l'utente corrente
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<DashboardStatsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard()
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var stats = await _dashboardService.GetUserDashboardAsync(userId, userRole);

            return Ok(new ApiResponse<DashboardStatsDto>
            {
                Success = true,
                Data = stats
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero dashboard");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni dashboard multi-sede per Owner
    /// </summary>
    [HttpGet("company")]
    [Authorize(Roles = "SuperAdmin,Owner")]
    [ProducesResponseType(typeof(ApiResponse<CompanyDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCompanyDashboard()
    {
        try
        {
            var companyIdClaim = User.FindFirst("CompanyId")?.Value;
            if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out var companyId))
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Utente non associato a nessuna azienda"
                });
            }

            var dashboard = await _dashboardService.GetCompanyDashboardAsync(companyId);

            return Ok(new ApiResponse<CompanyDashboardDto>
            {
                Success = true,
                Data = dashboard
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero dashboard aziendale");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni statistiche per una singola sede
    /// </summary>
    [HttpGet("site/{siteId}")]
    [Authorize(Roles = "SuperAdmin,Owner,Manager")]
    [ProducesResponseType(typeof(ApiResponse<SiteDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSiteDashboard(int siteId)
    {
        try
        {
            var stats = await _dashboardService.GetSiteDashboardAsync(siteId);

            return Ok(new ApiResponse<SiteDashboardDto>
            {
                Success = true,
                Data = stats
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero dashboard sede {SiteId}", siteId);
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
        return (int.Parse(userIdClaim!), Enum.Parse<UserRole>(roleClaim!));
    }
}
