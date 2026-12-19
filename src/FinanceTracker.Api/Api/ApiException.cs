using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Api;

internal sealed class ApiException(ProblemDetails problem) : Exception(problem.Detail ?? problem.Title)
{
    public ProblemDetails Problem { get; } = problem;

    public static ApiException Invalid(string field, string message) =>
        new(new ValidationProblemDetails(new Dictionary<string, string[]> { [field] = [message] })
        {
            Status = StatusCodes.Status400BadRequest
        });

    public static ApiException NotFound(string resource) =>
        new(new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Resource not found",
            Detail = $"The requested {resource} was not found."
        });

    public static ApiException DemoAccountRestricted() =>
        new(new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Account settings are unavailable during a demo."
        });

    public static ApiException InvalidCredentials() =>
        new(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Invalid credentials",
            Detail = "The email or password is incorrect."
        });
}
