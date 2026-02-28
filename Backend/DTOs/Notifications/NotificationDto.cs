using Turna.Backend.Models;

namespace Turna.Backend.DTOs.Notifications;

/// <summary>
/// DTO per la risposta con informazioni sulla notifica
/// </summary>
public class NotificationDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? RelatedEntityType { get; set; }
    public int? RelatedEntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime SentAt { get; set; }
}

/// <summary>
/// DTO per filtri ricerca notifiche
/// </summary>
public class NotificationFilterDto
{
    public bool? IsRead { get; set; }
    public NotificationType? Type { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
