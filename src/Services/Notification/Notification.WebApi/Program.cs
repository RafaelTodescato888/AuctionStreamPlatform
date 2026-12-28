using CrossCutting.EF.Common.Extensions;
using CrossCutting.Extensions;
using Notification.Infrastructure.Context;
using Notification.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddSharedJson(builder.Environment.ContentRootPath);

builder.Services.AddHttpContextAccessor();

builder.Services.AddOpenApi();

builder.Services.AddJwtCustomConfiguration(builder.Configuration);

builder.Services.AddAuthorization();

builder.Services
    .ConfigureInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsEnvironment("Testing"))
{
    app.Services.ConfigureMigrations<NotificationContext>();
}

app.UseHttpsRedirection();

app.Run();
