namespace Notification.Domain.Enums;

public enum ENotificationStatus
{
    PENDING = 1,
    PROCESSING,
    SENT,
    FAILED,
    CANCELLED,
    DEAD_LETTER
}
