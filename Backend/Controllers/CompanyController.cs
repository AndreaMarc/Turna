using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.Companies;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

[ApiController]
[Route("api/companies")]
[Authorize]
[Produces("application/json")]
public class CompanyController : ControllerBase
{
    private readonly ICompanyService _companyService;
    private readonly ILogger<CompanyController> _logger;

    public CompanyController(ICompanyService companyService, ILogger<CompanyController> logger)
    {
        _companyService = companyService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> GetCompanies([FromQuery] CompanyFilterDto filter)
    {
        try
        {
            var response = await _companyService.GetCompaniesAsync(filter);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero aziende");
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "SuperAdmin,Owner")]
    public async Task<IActionResult> GetCompanyById(int id)
    {
        try
        {
            // Owner puo' vedere solo la propria
            var role = GetCurrentUserRole();
            if (role == UserRole.Owner)
            {
                var companyIdClaim = User.FindFirst("CompanyId")?.Value;
                if (companyIdClaim == null || int.Parse(companyIdClaim) != id)
                    return Forbid();
            }

            var company = await _companyService.GetCompanyByIdAsync(id);
            if (company == null)
                return NotFound(new ApiResponse<object> { Success = false, Message = "Azienda non trovata" });

            return Ok(new ApiResponse<CompanyDto> { Success = true, Data = company });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero azienda {CompanyId}", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> CreateCompany([FromBody] CreateCompanyDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Dati non validi",
                    Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToArray()
                });

            var company = await _companyService.CreateCompanyWithOwnerAsync(dto);

            return CreatedAtAction(nameof(GetCompanyById), new { id = company.Id },
                new ApiResponse<CompanyDto> { Success = true, Data = company, Message = "Azienda creata con successo" });
        }
        catch (ConflictException ex)
        {
            return Conflict(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella creazione azienda");
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "SuperAdmin,Owner")]
    public async Task<IActionResult> UpdateCompany(int id, [FromBody] UpdateCompanyDto dto)
    {
        try
        {
            var (userId, userRole) = GetCurrentUserInfo();
            var company = await _companyService.UpdateCompanyAsync(id, dto, userId, userRole);

            if (company == null)
                return NotFound(new ApiResponse<object> { Success = false, Message = "Azienda non trovata" });

            return Ok(new ApiResponse<CompanyDto> { Success = true, Data = company, Message = "Azienda aggiornata" });
        }
        catch (UnauthorizedException)
        {
            return Forbid();
        }
        catch (ConflictException ex)
        {
            return Conflict(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nell'aggiornamento azienda {CompanyId}", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> DeactivateCompany(int id)
    {
        try
        {
            var result = await _companyService.DeactivateCompanyAsync(id);
            if (!result)
                return NotFound(new ApiResponse<object> { Success = false, Message = "Azienda non trovata" });

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella disattivazione azienda {CompanyId}", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    private int GetCurrentUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    private UserRole GetCurrentUserRole() => Enum.Parse<UserRole>(User.FindFirst(ClaimTypes.Role)!.Value);
    private (int userId, UserRole role) GetCurrentUserInfo() => (GetCurrentUserId(), GetCurrentUserRole());
}
