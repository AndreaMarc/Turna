using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.Loyalty;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

/// <summary>
/// Controller per gestione punti loyalty
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class PointsController : ControllerBase
{
    private readonly IPointsService _pointsService;
    private readonly ILogger<PointsController> _logger;

    public PointsController(
        IPointsService pointsService,
        ILogger<PointsController> logger)
    {
        _pointsService = pointsService;
        _logger = logger;
    }

    // ========================
    // EMPLOYEE ENDPOINTS
    // ========================

    /// <summary>
    /// Cerca un cliente tramite codice loyalty (per dipendenti)
    /// </summary>
    [HttpGet("lookup")]
    [Authorize(Roles = "SuperAdmin,Owner,Manager,Employee")]
    [ProducesResponseType(typeof(ApiResponse<CustomerLookupDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LookupCustomer([FromQuery] string code)
    {
        try
        {
            var companyId = GetCompanyId();
            var customer = await _pointsService.LookupCustomerAsync(code, companyId);

            return Ok(new ApiResponse<CustomerLookupDto>
            {
                Success = true,
                Data = customer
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
            _logger.LogError(ex, "Errore durante la ricerca cliente con codice {Code}", code);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Assegna punti a un cliente (per dipendenti)
    /// </summary>
    [HttpPost("assign")]
    [Authorize(Roles = "SuperAdmin,Owner,Manager,Employee")]
    [ProducesResponseType(typeof(ApiResponse<PointsTransactionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignPoints([FromBody] AssignPointsRequest request)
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
            var siteId = GetSiteId();
            var userId = GetCurrentUserId();

            var transaction = await _pointsService.AssignPointsAsync(request, companyId, siteId, userId);

            return Ok(new ApiResponse<PointsTransactionDto>
            {
                Success = true,
                Data = transaction,
                Message = "Punti assegnati con successo"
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
            _logger.LogError(ex, "Errore durante l'assegnazione punti");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Detrai punti da un cliente (per dipendenti)
    /// </summary>
    [HttpPost("deduct")]
    [Authorize(Roles = "SuperAdmin,Owner,Manager,Employee")]
    [ProducesResponseType(typeof(ApiResponse<PointsTransactionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeductPoints([FromBody] DeductPointsRequest request)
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
            var siteId = GetSiteId();
            var userId = GetCurrentUserId();

            var transaction = await _pointsService.DeductPointsAsync(request, companyId, siteId, userId);

            return Ok(new ApiResponse<PointsTransactionDto>
            {
                Success = true,
                Data = transaction,
                Message = "Punti detratti con successo"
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
            _logger.LogError(ex, "Errore durante la detrazione punti");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    // ========================
    // CUSTOMER ENDPOINTS
    // ========================

    /// <summary>
    /// Ottieni lo storico punti per un'azienda (per clienti)
    /// </summary>
    [HttpGet("history/{companyId}")]
    [Authorize]
    [ProducesResponseType(typeof(PagedResponse<PointsTransactionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetPointsHistory(
        int companyId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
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

            var customerId = GetCurrentUserId();
            // Find the CustomerLoyalty for this customer+company
            var loyalty = await _pointsService.LookupCustomerByCustomerIdAsync(customerId, companyId);
            var response = await _pointsService.GetTransactionsAsync(loyalty.CustomerLoyaltyId, page, pageSize);

            return Ok(response);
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
            _logger.LogError(ex, "Errore durante il recupero storico punti");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Riscatta un premio (per clienti)
    /// </summary>
    [HttpPost("redeem")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<PrizeRedemptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RedeemPrize([FromBody] RedeemPrizeRequest request)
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

            var customerId = GetCurrentUserId();
            var redemption = await _pointsService.RedeemPrizeAsync(customerId, request);

            return Ok(new ApiResponse<PrizeRedemptionDto>
            {
                Success = true,
                Data = redemption,
                Message = "Premio riscattato con successo"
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
            _logger.LogError(ex, "Errore durante il riscatto premio");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    private int GetCurrentUserId()
    {
        return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
    }

    private int GetCompanyId()
    {
        var claim = User.FindFirst("CompanyId")?.Value;
        return int.Parse(claim!);
    }

    private int GetSiteId()
    {
        var claim = User.FindFirst("SiteId")?.Value;
        return int.Parse(claim!);
    }
}
