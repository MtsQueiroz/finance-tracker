using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace FinanceTracker.Api.Api;

internal static class ApiProblemResponses
{
    internal static string TraceId(HttpContext context) => Activity.Current?.Id ?? context.TraceIdentifier;

    public static void AddApiProblemResponses(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions.TryAdd("traceId", TraceId(context.HttpContext)));
        services.AddExceptionHandler<ApiExceptionHandler>();
    }

    public static void UseApiStatusPages(this IApplicationBuilder app)
    {
        app.UseStatusCodePages(context =>
        {
            var http = context.HttpContext;
            return http.Request.Path.StartsWithSegments("/api")
                ? WriteAsync(http, new ProblemDetails { Status = http.Response.StatusCode }, http.RequestAborted)
                : Task.CompletedTask;
        });
    }

    public static async Task WriteAsync(HttpContext context, ProblemDetails problem, CancellationToken cancellationToken)
    {
        var status = problem.Status ?? StatusCodes.Status500InternalServerError;
        problem.Status = context.Response.StatusCode = status;
        problem.Title ??= ReasonPhrases.GetReasonPhrase(status);
        problem.Extensions.TryAdd("traceId", TraceId(context));

        var writer = context.RequestServices.GetRequiredService<IProblemDetailsService>();
        var details = new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem };
        if (!await writer.TryWriteAsync(details))
        {
            await context.Response.WriteAsJsonAsync(problem, options: null,
                contentType: "application/problem+json", cancellationToken: cancellationToken);
        }
    }
}
