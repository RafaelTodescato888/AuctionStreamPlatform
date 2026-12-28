using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace CrossCutting.Extensions;

public static class JwtBearerConfigurationExtensions
{
    public static IServiceCollection AddJwtCustomConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSecret = Environment.GetEnvironmentVariable("TOKEN_JWTSECRET") ??
                configuration["TOKEN_JWTSECRET"] ??
                throw new ArgumentNullException("Could not find the TOKEN_JWTSECRET environment variable");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new()
                    {
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidateIssuer = false,
                        ValidateAudience = false,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwtSecret)
                        ),
                        RoleClaimType = ClaimTypes.Role
                    };
                });

        return services;
    }
}
