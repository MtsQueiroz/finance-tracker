using System.Globalization;
using System.Threading.RateLimiting;

namespace FinanceTracker.Api.Api;

internal static class CredentialRateLimiting
{
    public const string Policy = "credentials";

    public static void AddCredentialRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRateLimiter(options =>
        {
            var permitLimit = configuration.GetValue("Auth:CredentialPermitLimit", 15);
            if (permitLimit < 1)
            {
                throw new InvalidOperationException("Auth:CredentialPermitLimit must be greater than zero.");
            }

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Policy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((long)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                return ValueTask.CompletedTask;
            };
        });
    }
}
