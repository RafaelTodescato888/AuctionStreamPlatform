using CrossCutting.EF.Common.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace Notification.Domain.Entities;

public class Notifications : BaseEntity
{
    public Guid? EventId { get; init; }
    public Guid UserId { get; init; }
    public string Recipient { get; init; } = string.Empty;
    public string? Subject { get; init; }
    public GCNotificationStatus Status { get; init; }
    public DateTime? ScheduledAt { get; init; }
    public DateTime? SentAt { get; init; }
    public Guid NotificationTemplateId { get; init; }

    #region [Foreign Keys]
    [ForeignKey(nameof(NotificationTemplateId))]
    public NotificationsTemplate NotificationTemplate { get; init; } = null!;
    #endregion
}
