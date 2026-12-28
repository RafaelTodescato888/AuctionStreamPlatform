using CrossCutting.EF.Common.Entities;
using Notification.Domain.Enums;

namespace Notification.Domain.Entities;

public class NotificationsPreference : BaseEntity
{
    public Guid UserId { get; init; }
    public EChannelType ChannelType { get; init; }
    public string NotificationType { get; init; } = string.Empty;
    public bool IsEnabled { get; set; }
    public string? Locale { get; set; }
}
