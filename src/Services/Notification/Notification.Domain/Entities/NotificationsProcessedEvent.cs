namespace Notification.Domain.Entities;

public class NotificationsProcessedEvent
{
    public Guid EventId { get; init; }
    public string Topic { get; init; } = string.Empty;
    public string ConsumerName { get; init; } = string.Empty;
    public DateTime ProcessedAt { get; init; }
    public Guid? CorrelationId { get; init; }
    public string? PayloadHash { get; init; }
}
