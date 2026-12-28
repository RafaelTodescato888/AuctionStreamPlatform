using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using User.Domain.Constants.Configuration;

namespace User.Domain.Extensions;

public static class AddConfigurationsExtensions
{
    public static IServiceCollection AddConfigurations(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TokenGenerationConfig>(configuration.GetSection(nameof(TokenGenerationConfig)));
        services.Configure<AdminCredentialsConfig>(configuration.GetSection(nameof(AdminCredentialsConfig)));
        services.Configure<LoginAttemptsConfig>(configuration.GetSection(nameof(LoginAttemptsConfig)));
        services.Configure<UserVerificationsConfig>(configuration.GetSection(nameof(UserVerificationsConfig)));

        return services;
    }
}
