namespace FinanceTracker.Api.Api;

internal static class ResponseSecurityHeaders
{
    public static void UseResponseSecurityHeaders(this IApplicationBuilder app, bool swaggerEnabled)
    {
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers["Referrer-Policy"] = "no-referrer";
                if (context.Request.Path.StartsWithSegments("/api"))
                {
                    headers.CacheControl = "no-store";
                }
                else if (!swaggerEnabled || !context.Request.Path.StartsWithSegments("/swagger"))
                {
                    headers.ContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self'; " +
                        "object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
                }

                return Task.CompletedTask;
            });

            await next(context);
        });
    }
}
