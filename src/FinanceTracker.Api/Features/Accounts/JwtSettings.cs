using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using FinanceTracker.Api.Domain;
using Microsoft.IdentityModel.Tokens;

namespace FinanceTracker.Api.Features.Accounts;

public sealed record JwtSettings(string Issuer, string Audience, int LifetimeMinutes, SymmetricSecurityKey Key)
{
    public const string SecurityStampClaim = "sst";

    public static JwtSettings Load(IConfiguration configuration)
    {
        var section = configuration.GetSection("Jwt");
        var issuer = section["Issuer"];
        var audience = section["Audience"];
        var lifetime = section.GetValue<int>("LifetimeMinutes");
        var encodedKey = section["SigningKey"] ?? string.Empty;
        var key = new byte[32];

        if (!Convert.TryFromBase64String(encodedKey, key, out var keyLength) || keyLength != key.Length)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be a Base64-encoded 32-byte secret.");
        }

        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience) || lifetime is < 5 or > 60)
        {
            throw new InvalidOperationException("Configure JWT issuer, audience and a lifetime of 5 to 60 minutes.");
        }

        return new JwtSettings(issuer, audience, lifetime, new SymmetricSecurityKey(key));
    }

    public LoginResponse Issue(UserAccount user, DateTimeOffset now)
    {
        var expiresAt = now.AddMinutes(LifetimeMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Convert.ToHexString(RandomNumberGenerator.GetBytes(16))),
            new Claim(SecurityStampClaim, user.SecurityStamp.ToString())
        };
        var token = new JwtSecurityToken(Issuer, Audience, claims, now.UtcDateTime, expiresAt.UtcDateTime,
            new SigningCredentials(Key, SecurityAlgorithms.HmacSha256));

        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expiresAt,
            AccountService.ToResponse(user));
    }
}
