using CrossCutting.EF.Common.Entities;

namespace Notification.Domain.Entities;

public class NotificationsTemplate : BaseEntity
{
    public string Key { get; init; } = string.Empty;
    public string Locale { get; init; } = string.Empty;
    public string SubjectTemplate { get; init; } = string.Empty;
    public string BodyTemplate { get; init; } = string.Empty;
    public int Version { get; init; }
    public bool IsActive { get; init; }
}
