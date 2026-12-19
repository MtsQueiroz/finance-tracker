using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FinanceTracker.Api.Features.Accounts;
using FinanceTracker.Api.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace FinanceTracker.Api.Api;

internal static class FinanceAuthentication
{
    public static void AddFinanceAuthentication(this IServiceCollection services)
    {
        services.AddSingleton(provider => JwtSettings.Load(provider.GetRequiredService<IConfiguration>()));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme).Configure<JwtSettings>((options, jwt) =>
        {
            options.MapInboundClaims = false;
            options.IncludeErrorDetails = false;
            options.SaveToken = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = jwt.Key,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(10)
            };
            options.Events = new JwtBearerEvents { OnTokenValidated = VerifyAccountAsync };
        });
    }

    private static async Task VerifyAccountAsync(TokenValidatedContext context)
    {
        if (!Guid.TryParse(context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            || !Guid.TryParse(context.Principal?.FindFirstValue(JwtSettings.SecurityStampClaim), out var stamp))
        {
            context.Fail("Invalid account claims.");
            return;
        }

        var database = context.HttpContext.RequestServices.GetRequiredService<FinanceDbContext>();
        var now = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        var currentSession = await database.Users.AsNoTracking()
            .AnyAsync(user => user.Id == id && user.SecurityStamp == stamp
                && (user.DemoExpiresAt == null || user.DemoExpiresAt > now), context.HttpContext.RequestAborted);
        if (!currentSession)
        {
            context.Fail("The account session is no longer valid.");
        }
    }
}
