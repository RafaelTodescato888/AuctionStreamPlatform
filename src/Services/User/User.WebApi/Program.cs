using CrossCutting.EF.Common.Extensions;
using CrossCutting.Extensions;
using CrossCutting.Log.Common.Extensions;
using User.Application.Extensions.UseCases;
using User.Domain.Constants.Service;
using User.Domain.Extensions;
using User.Infrastructure.Context;
using User.Infrastructure.Extensions;
using User.WebApi.Extensions.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddSharedJson(builder.Environment.ContentRootPath);

builder.Services.AddHttpContextAccessor();

builder.Services.AddConfigurations(builder.Configuration);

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
    app.Services.ConfigureMigrations<UserContext>();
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