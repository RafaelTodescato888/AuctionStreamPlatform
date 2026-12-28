using Notification.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace Notification.Domain.Entities;

public class NotificationsAttempt
{
    public Guid Id { get; init; }
    public int AttemptNumber { get; init; }
    public string? Provider { get; init; }
    public string? ProviderMessageId { get; init; }
    public ENotificationAttemptStatus Status { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
    public DateTime? AttemptedAt { get; init; }
    public DateTime? NextRetryAt { get; init; }
    public Guid NotificationId { get; init; }

    #region [Foreign Keys]
    [ForeignKey(nameof(NotificationId))]
    public Notifications Notification { get; init; } = null!;
    #endregion
}
