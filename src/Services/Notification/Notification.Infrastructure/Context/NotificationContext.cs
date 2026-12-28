using CrossCutting.EF.Common.Context;
using Microsoft.EntityFrameworkCore;
using Notification.Domain.Entities;

namespace Notification.Infrastructure.Context;

public sealed class NotificationContext(DbContextOptions<NotificationContext> options) : DbContextBase<NotificationContext>(options)
{
    #region
    public DbSet<Notifications> Notifications { get; set; }
    public DbSet<NotificationsAttempt> NotificationsAttempts { get; set; }
    public DbSet<NotificationsPreference> NotificationsPreferences { get; set; }
    public DbSet<NotificationsProcessedEvent> NotificationsProcessedEvents { get; set; }
    public DbSet<NotificationsTemplate> NotificationsTemplates { get; set; }
    #endregion
}
