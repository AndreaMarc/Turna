using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Turna.Backend.DTOs.Notifications;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;
using Turna.Backend.Services;

namespace Turna.Backend.Controllers;

/// <summary>
/// Controller per gestione notifiche
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(
        INotificationService notificationService,
        ILogger<NotificationsController> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    /// <summary>
    /// Ottieni lista notifiche con filtri e paginazione
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<NotificationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotifications([FromQuery] NotificationFilterDto filter)
    {
        try
        {
            var userId = GetCurrentUserId();
            var response = await _notificationService.GetNotificationsAsync(filter, userId);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero notifiche");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni dettagli notifica per ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<NotificationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetNotificationById(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var notification = await _notificationService.GetNotificationByIdAsync(id, userId);

            if (notification == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Notifica con ID {id} non trovata"
                });
            }

            return Ok(new ApiResponse<NotificationDto>
            {
                Success = true,
                Data = notification
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero notifica {NotificationId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Ottieni conteggio notifiche non lette
    /// </summary>
    [HttpGet("unread/count")]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount()
    {
        try
        {
            var userId = GetCurrentUserId();
            var count = await _notificationService.GetUnreadCountAsync(userId);

            return Ok(new ApiResponse<int>
            {
                Success = true,
                Data = count,
                Message = $"{count} notifiche non lette"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel conteggio notifiche non lette");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Segna notifica come letta
    /// </summary>
    [HttpPut("{id}/mark-read")]
    [ProducesResponseType(typeof(ApiResponse<NotificationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var notification = await _notificationService.MarkAsReadAsync(id, userId);

            return Ok(new ApiResponse<NotificationDto>
            {
                Success = true,
                Data = notification,
                Message = "Notifica segnata come letta"
            });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ApiResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel segnare notifica {NotificationId} come letta", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    /// <summary>
    /// Segna tutte le notifiche come lette
    /// </summary>
    [HttpPut("mark-all-read")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead()
    {
        try
        {
            var userId = GetCurrentUserId();
            await _notificationService.MarkAllAsReadAsync(userId);

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Tutte le notifiche sono state segnate come lette"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel segnare tutte le notifiche come lette");
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    /// <summary>
    /// Elimina notifica
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteNotification(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var deleted = await _notificationService.DeleteNotificationAsync(id, userId);

            if (!deleted)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Notifica con ID {id} non trovata"
                });
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nell'eliminazione notifica {NotificationId}", id);
            return StatusCode(500, new ApiResponse<object> { Success = false, Message = "Errore interno del server" });
        }
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.Parse(userIdClaim!);
    }
}
