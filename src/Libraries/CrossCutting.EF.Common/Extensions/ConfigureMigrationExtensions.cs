using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CrossCutting.EF.Common.Extensions;

public static class ConfigureMigrationExtensions
{
    public static void ConfigureMigrations<TContext>(this IServiceProvider serviceProvider)
        where TContext : DbContext
    {
        using var serviceScope = serviceProvider.GetRequiredService<IServiceScopeFactory>().CreateScope();
        using var context = serviceScope.ServiceProvider.GetService<TContext>();

        context?.Database.Migrate();
    }
}
