using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notification.Domain.Entities;

namespace Notification.Infrastructure.Context.Configurations;

internal sealed class NotificationsProcessedEventConfigurations : IEntityTypeConfiguration<NotificationsProcessedEvent>
{
    public void Configure(EntityTypeBuilder<NotificationsProcessedEvent> builder)
    {
        builder.HasKey(npe => npe.EventId);
    }
}
