using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Turna.Backend.Configuration;
using Turna.Backend.Models;

namespace Turna.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TimeEntriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<TimeEntriesController> _logger;

    public TimeEntriesController(ApplicationDbContext context, ILogger<TimeEntriesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Check-in - Registra l'entrata del dipendente
    /// </summary>
    [HttpPost("check-in")]
    public async Task<ActionResult<ApiResponse<TimeEntry>>> CheckIn([FromBody] CheckInRequest request)
    {
        try
        {
            var userIdClaim = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new ApiResponse<TimeEntry>
                {
                    Success = false,
                    Message = "Utente non autenticato"
                });
            }

            var user = await _context.Users
                .Include(u => u.Site)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null || user.SiteId == null)
            {
                return NotFound(new ApiResponse<TimeEntry>
                {
                    Success = false,
                    Message = "Dipendente non trovato o non assegnato a una sede"
                });
            }

            // Verifica se c'è già un check-in attivo (senza check-out)
            var lastEntry = await _context.TimeEntries
                .Where(e => e.EmployeeId == userId)
                .OrderByDescending(e => e.Timestamp)
                .FirstOrDefaultAsync();

            if (lastEntry != null && lastEntry.Type == TimeEntryType.CheckIn)
            {
                return BadRequest(new ApiResponse<TimeEntry>
                {
                    Success = false,
                    Message = "Hai già effettuato il check-in. Effettua prima il check-out."
                });
            }

            // Trova il turno corrente se disponibile
            var now = DateTime.UtcNow;
            var shift = await _context.Shifts
                .Where(s => s.EmployeeId == userId &&
                           s.StartTime.Date == now.Date &&
                           s.Status == ShiftStatus.Scheduled)
                .FirstOrDefaultAsync();

            // Crea la timbratura di entrata
            var timeEntry = new TimeEntry
            {
                EmployeeId = userId,
                SiteId = user.SiteId.Value,
                ShiftId = shift?.Id,
                Type = TimeEntryType.CheckIn,
                Timestamp = now,
                GpsCoordinates = request.GpsCoordinates,
                Notes = request.Notes
            };

            _context.TimeEntries.Add(timeEntry);

            // Aggiorna il turno se esiste
            if (shift != null)
            {
                shift.ActualStartTime = now;
                shift.Status = ShiftStatus.InProgress;
                shift.UpdatedAt = now;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Check-in registrato per utente {UserId} alle {Timestamp}", userId, now);

            return Ok(new ApiResponse<TimeEntry>
            {
                Success = true,
                Message = "Check-in effettuato con successo",
                Data = timeEntry
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore durante il check-in");
            return StatusCode(500, new ApiResponse<TimeEntry>
            {
                Success = false,
                Message = "Errore durante il check-in"
            });
        }
    }

    /// <summary>
    /// Check-out - Registra l'uscita del dipendente
    /// </summary>
    [HttpPost("check-out")]
    public async Task<ActionResult<ApiResponse<TimeEntry>>> CheckOut([FromBody] CheckOutRequest request)
    {
        try
        {
            var userIdClaim = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new ApiResponse<TimeEntry>
                {
                    Success = false,
                    Message = "Utente non autenticato"
                });
            }

            var user = await _context.Users
                .Include(u => u.Site)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null || user.SiteId == null)
            {
                return NotFound(new ApiResponse<TimeEntry>
                {
                    Success = false,
                    Message = "Dipendente non trovato o non assegnato a una sede"
                });
            }

            // Verifica se c'è un check-in attivo
            var lastEntry = await _context.TimeEntries
                .Where(e => e.EmployeeId == userId)
                .OrderByDescending(e => e.Timestamp)
                .FirstOrDefaultAsync();

            if (lastEntry == null || lastEntry.Type == TimeEntryType.CheckOut)
            {
                return BadRequest(new ApiResponse<TimeEntry>
                {
                    Success = false,
                    Message = "Devi prima effettuare il check-in"
                });
            }

            var now = DateTime.UtcNow;

            // Crea la timbratura di uscita
            var timeEntry = new TimeEntry
            {
                EmployeeId = userId,
                SiteId = user.SiteId.Value,
                ShiftId = lastEntry.ShiftId,
                Type = TimeEntryType.CheckOut,
                Timestamp = now,
                GpsCoordinates = request.GpsCoordinates,
                Notes = request.Notes
            };

            _context.TimeEntries.Add(timeEntry);

            // Aggiorna il turno se esiste
            if (lastEntry.ShiftId.HasValue)
            {
                var shift = await _context.Shifts.FindAsync(lastEntry.ShiftId.Value);
                if (shift != null)
                {
                    shift.ActualEndTime = now;
                    shift.Status = ShiftStatus.Completed;
                    shift.UpdatedAt = now;
                }
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Check-out registrato per utente {UserId} alle {Timestamp}", userId, now);

            return Ok(new ApiResponse<TimeEntry>
            {
                Success = true,
                Message = "Check-out effettuato con successo",
                Data = timeEntry
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore durante il check-out");
            return StatusCode(500, new ApiResponse<TimeEntry>
            {
                Success = false,
                Message = "Errore durante il check-out"
            });
        }
    }

    /// <summary>
    /// Ottieni lo stato corrente del dipendente (check-in o check-out)
    /// </summary>
    [HttpGet("status")]
    public async Task<ActionResult<ApiResponse<TimeEntryStatusResponse>>> GetStatus()
    {
        try
        {
            var userIdClaim = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new ApiResponse<TimeEntryStatusResponse>
                {
                    Success = false,
                    Message = "Utente non autenticato"
                });
            }

            var lastEntry = await _context.TimeEntries
                .Where(e => e.EmployeeId == userId)
                .OrderByDescending(e => e.Timestamp)
                .FirstOrDefaultAsync();

            var response = new TimeEntryStatusResponse
            {
                IsCheckedIn = lastEntry != null && lastEntry.Type == TimeEntryType.CheckIn,
                LastEntry = lastEntry
            };

            return Ok(new ApiResponse<TimeEntryStatusResponse>
            {
                Success = true,
                Data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore durante il recupero dello stato");
            return StatusCode(500, new ApiResponse<TimeEntryStatusResponse>
            {
                Success = false,
                Message = "Errore durante il recupero dello stato"
            });
        }
    }

    /// <summary>
    /// Ottieni le presenze per una sede specifica (per manager/owner)
    /// </summary>
    [HttpGet("site/{siteId}/attendance")]
    [Authorize(Roles = "Manager,Owner,SuperAdmin")]
    public async Task<ActionResult<ApiResponse<SiteAttendanceResponse>>> GetSiteAttendance(int siteId, [FromQuery] DateTime? date = null)
    {
        try
        {
            var targetDate = date?.Date ?? DateTime.UtcNow.Date;

            // Verifica che l'utente abbia accesso a questa sede
            var userIdClaim = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new ApiResponse<SiteAttendanceResponse>
                {
                    Success = false,
                    Message = "Utente non autenticato"
                });
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound(new ApiResponse<SiteAttendanceResponse>
                {
                    Success = false,
                    Message = "Utente non trovato"
                });
            }

            // Solo manager della sede, owner e superadmin possono vedere le presenze
            if (user.Role == UserRole.Manager && user.SiteId != siteId)
            {
                return Forbid();
            }

            // Ottieni tutti i dipendenti della sede
            var employees = await _context.Users
                .Where(u => u.SiteId == siteId && u.Role == UserRole.Employee && u.IsActive)
                .ToListAsync();

            // Ottieni i turni previsti per oggi
            var scheduledShifts = await _context.Shifts
                .Where(s => s.SiteId == siteId &&
                           s.StartTime.Date == targetDate &&
                           s.Status != ShiftStatus.Cancelled)
                .Include(s => s.Employee)
                .ToListAsync();

            // Ottieni le timbrature di oggi
            var todayEntries = await _context.TimeEntries
                .Where(e => e.SiteId == siteId &&
                           e.Timestamp.Date == targetDate)
                .Include(e => e.Employee)
                .OrderBy(e => e.Timestamp)
                .ToListAsync();

            // Calcola le statistiche di presenza
            var checkedInEmployees = new List<EmployeeAttendance>();
            var checkedOutEmployees = new List<EmployeeAttendance>();

            foreach (var employee in employees)
            {
                var lastEntry = todayEntries
                    .Where(e => e.EmployeeId == employee.Id)
                    .OrderByDescending(e => e.Timestamp)
                    .FirstOrDefault();

                if (lastEntry != null)
                {
                    var attendance = new EmployeeAttendance
                    {
                        EmployeeId = employee.Id,
                        EmployeeName = employee.FullName,
                        LastEntryType = lastEntry.Type,
                        LastEntryTime = lastEntry.Timestamp
                    };

                    if (lastEntry.Type == TimeEntryType.CheckIn)
                    {
                        checkedInEmployees.Add(attendance);
                    }
                    else
                    {
                        checkedOutEmployees.Add(attendance);
                    }
                }
            }

            var response = new SiteAttendanceResponse
            {
                SiteId = siteId,
                Date = targetDate,
                TotalEmployees = employees.Count,
                ScheduledEmployees = scheduledShifts.Count(s => s.EmployeeId.HasValue),
                CurrentlyPresent = checkedInEmployees.Count,
                CheckedInEmployees = checkedInEmployees,
                CheckedOutEmployees = checkedOutEmployees
            };

            return Ok(new ApiResponse<SiteAttendanceResponse>
            {
                Success = true,
                Data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore durante il recupero delle presenze");
            return StatusCode(500, new ApiResponse<SiteAttendanceResponse>
            {
                Success = false,
                Message = "Errore durante il recupero delle presenze"
            });
        }
    }

    /// <summary>
    /// Ottieni la cronologia delle timbrature per un dipendente
    /// </summary>
    [HttpGet("history")]
    public async Task<ActionResult<ApiResponse<List<TimeEntry>>>> GetHistory(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var userIdClaim = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new ApiResponse<List<TimeEntry>>
                {
                    Success = false,
                    Message = "Utente non autenticato"
                });
            }

            var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
            var end = endDate ?? DateTime.UtcNow;

            var entries = await _context.TimeEntries
                .Where(e => e.EmployeeId == userId &&
                           e.Timestamp >= start &&
                           e.Timestamp <= end)
                .Include(e => e.Site)
                .Include(e => e.Shift)
                .OrderByDescending(e => e.Timestamp)
                .ToListAsync();

            return Ok(new ApiResponse<List<TimeEntry>>
            {
                Success = true,
                Data = entries
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore durante il recupero della cronologia");
            return StatusCode(500, new ApiResponse<List<TimeEntry>>
            {
                Success = false,
                Message = "Errore durante il recupero della cronologia"
            });
        }
    }
}

// DTOs
public class CheckInRequest
{
    public string? GpsCoordinates { get; set; }
    public string? Notes { get; set; }
}

public class CheckOutRequest
{
    public string? GpsCoordinates { get; set; }
    public string? Notes { get; set; }
}

public class TimeEntryStatusResponse
{
    public bool IsCheckedIn { get; set; }
    public TimeEntry? LastEntry { get; set; }
}

public class SiteAttendanceResponse
{
    public int SiteId { get; set; }
    public DateTime Date { get; set; }
    public int TotalEmployees { get; set; }
    public int ScheduledEmployees { get; set; }
    public int CurrentlyPresent { get; set; }
    public List<EmployeeAttendance> CheckedInEmployees { get; set; } = new();
    public List<EmployeeAttendance> CheckedOutEmployees { get; set; } = new();
}

public class EmployeeAttendance
{
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public TimeEntryType LastEntryType { get; set; }
    public DateTime LastEntryTime { get; set; }
}
