using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notification.Domain.Entities;

namespace Notification.Infrastructure.Context.Configurations;

internal sealed class NotificationsPreferenceConfigurations : IEntityTypeConfiguration<NotificationsPreference>
{
    public void Configure(EntityTypeBuilder<NotificationsPreference> builder)
    {
        builder.HasKey(np => new { np.UserId, np.ChannelType, np.NotificationType });
    }
}
