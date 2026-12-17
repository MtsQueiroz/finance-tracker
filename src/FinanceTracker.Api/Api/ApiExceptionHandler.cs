using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FinanceTracker.Api.Api;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ApiException apiException => apiException.Problem,
            DbUpdateConcurrencyException => Conflict("The resource changed. Reload it and try again."),
            DbUpdateException { InnerException: PostgresException postgres } => MapConstraint(postgres),
            _ => null
        };

        if (problem is null)
        {
            logger.LogError("Unhandled request failure ({ExceptionType}) in {Endpoint}. Trace ID {TraceId}",
                exception.GetType().Name, context.Features.Get<IExceptionHandlerFeature>()?.Endpoint?.DisplayName,
                ApiProblemResponses.TraceId(context));
            problem = new ProblemDetails
            {
                Status = 500,
                Title = "An unexpected error occurred."
            };
        }

        await ApiProblemResponses.WriteAsync(context, problem, cancellationToken);
        return true;
    }

    private static ProblemDetails? MapConstraint(PostgresException exception) =>
        (exception.SqlState, exception.ConstraintName) switch
        {
            (PostgresErrorCodes.UniqueViolation, "ux_users_email") =>
                Conflict("An account already uses this email."),
            (PostgresErrorCodes.UniqueViolation, "ux_categories_name") =>
                Conflict("A category with this name and type already exists."),
            (PostgresErrorCodes.UniqueViolation, "ux_budgets_month_category") =>
                Conflict("A budget already exists for this category and month."),
            (PostgresErrorCodes.ForeignKeyViolation, "fk_transactions_category" or "fk_budgets_category") =>
                Conflict("The category is in use or was changed. Reload the data and try again."),
            (PostgresErrorCodes.ForeignKeyViolation, "FK_categories_users_UserId"
                or "FK_transactions_users_UserId" or "FK_budgets_users_UserId") =>
                Conflict("The account changed. Sign in again and retry the request."),
            _ => null
        };

    private static ProblemDetails Conflict(string detail) =>
        new() { Status = 409, Title = "Conflict", Detail = detail };
}
