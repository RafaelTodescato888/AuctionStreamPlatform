using CrossCutting.Extensions;
using CrossCutting.Log.Common.Extensions;
using User.Application.Extensions.UseCases;
using User.Domain.Constants.Configuration;
using User.Domain.Constants.Service;
using User.Infrastructure.Extensions;
using User.WebApi.Extensions.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();

builder.Services.Configure<TokenGenerationConfig>(builder.Configuration.GetSection(nameof(TokenGenerationConfig)));
builder.Services.Configure<AdminCredentialsConfig>(builder.Configuration.GetSection(nameof(AdminCredentialsConfig)));
builder.Services.Configure<LoginAttemptsConfig>(builder.Configuration.GetSection(nameof(LoginAttemptsConfig)));
builder.Services.Configure<UserVerificationsConfig>(builder.Configuration.GetSection(nameof(UserVerificationsConfig)));

builder.Services.AddOpenApi();

builder.Services.AddJwtCustomConfiguration(builder.Configuration);

builder.Services.AddAuthorization();

builder.Services
    .ConfigureInfrastructure(builder.Configuration)
    .ConfigureRateLimiters();

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddObservability(
        builder.Configuration,
        builder.Host,
        ServiceNameConstants.Name);
}

builder.Services.AddJsonStringEnumConverter()
    .AddServices()
    .AddUseCases();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsEnvironment("Testing"))
{
    app.Services.ConfigureMigrations();
}

app.UseAuthentication();
app.UseAuthorization();

app.UseRateLimiter();

app.MapEndpoints();

if (!app.Environment.IsEnvironment("Testing"))
{
    app.MapPrometheusScrapingEndpoint()
    .DisableHttpMetrics();
}

app.Run();

public partial class Program { }