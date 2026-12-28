namespace Notification.Domain.Enums;

public enum ENotificationAttemptStatus
{
    STARTED = 1,
    SUCCEEDED,
    FAILED_RETRYABLE,
    FAILED_PERMANENT,
    UNKNOWN
}
