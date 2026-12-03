using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using User.Domain.Interfaces.Kafka.Producers.Register;
using User.Domain.Interfaces.Services.Metrics;
using User.Infrastructure.Context;
using User.Infrastructure.Seeds;
using User.IntegrationTests.Authentication;
using User.IntegrationTests.Fakes;

namespace User.IntegrationTests.Fixtures;

public sealed class UserApiFactory(string connectionString)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:USER_CONTEXT_DATA_SOURCE"] = connectionString,
                    ["TokenGenerationConfig:MaxBytes"] = "32",
                    ["TokenGenerationConfig:LanesNumber"] = "8",
                    ["TokenGenerationConfig:MemorySize"] = "131072",
                    ["TokenGenerationConfig:Iterations"] = "4",
                    ["TokenGenerationConfig:Hash"] = "HASH",
                    ["TokenGenerationConfig:JwtSecret"] = "integration-tests-secret-key-at-least-32-characters",
                    ["TokenGenerationConfig:DefaultExpiration"] = "300000",
                    ["AdminCredentialsConfig:Name"] = "Admin",
                    ["AdminCredentialsConfig:Email"] = "admin@asp.com",
                    ["AdminCredentialsConfig:Document"] = "00000000000000",
                    ["AdminCredentialsConfig:Password"] = "Admin@123456",
                    ["LoginAttemptsConfig:MaxFailedLoginAttempts"] = "5",
                    ["UserVerificationsConfig:MaxEmailConfirmationAttempts"] = "3",
                    ["ConnectionStrings:REDIS_DATA_SOURCE"] = "localhost:6379",
                    ["TokenGenerationConfig:JwtSecret"] =
                        "integration-tests-secret-key-at-least-32-characters"
                });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<UserContext>();

            services.AddDbContext<UserContext>((serviceProvider, options) =>
            {
                options.UseNpgsql(connectionString);
                options.UseAsyncUsersProfileSeeding(serviceProvider);
            });

            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();

            services.RemoveAll<IRegisterBidderProducer>();
            services.AddSingleton<IRegisterBidderProducer, FakeRegisterBidderProducer>();

            services.RemoveAll<IRegisterSellerProducer>();
            services.AddSingleton<IRegisterSellerProducer, FakeRegisterSellerProducer>();

            services.RemoveAll<IMetricsService>();
            services.AddSingleton<IMetricsService, MetricsTestFake>();

            services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        TestAuthenticationHandler.Scheme;

                    options.DefaultChallengeScheme =
                        TestAuthenticationHandler.Scheme;

                    options.DefaultForbidScheme =
                        TestAuthenticationHandler.Scheme;

                    options.DefaultScheme =
                        TestAuthenticationHandler.Scheme;
                })
                .AddScheme<
                    AuthenticationSchemeOptions,
                    TestAuthenticationHandler>(
                    TestAuthenticationHandler.Scheme,
                    _ => { });
        });
    }

    public void ConfigureMigrations()
    {
        using var scope = Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<UserContext>();

        context?.Database.Migrate();
    }
}
