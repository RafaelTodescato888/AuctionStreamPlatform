using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notification.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace Notification.Infrastructure.Extensions;

public static class ConfigureInfrastructureExtensions
{
    public static IServiceCollection ConfigureInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        return services
            .ConfigureContextDatabase(configuration);
    }

    private static IServiceCollection ConfigureContextDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = Environment.GetEnvironmentVariable("NOTIFICATION_CONTEXT_DATA_SOURCE")
                                   ?? configuration.GetConnectionString("NOTIFICATION_CONTEXT_DATA_SOURCE")
                                   ?? throw new ArgumentNullException("Could not find the NOTIFICATION_CONTEXT_DATA_SOURCE environment variable");
        services.AddDbContext<NotificationContext>((serviceProvider, options) =>
        {
            options.UseNpgsql(connectionString);
            options.LogTo(Console.WriteLine);
            options.EnableSensitiveDataLogging();
            options.EnableDetailedErrors();
        });
        return services;
    }
}
