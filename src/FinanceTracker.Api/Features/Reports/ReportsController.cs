using System.ComponentModel.DataAnnotations;
using FinanceTracker.Api.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Features.Reports;

[ApiController]
[Authorize]
[Route("api/reports")]
[ProducesResponseType<ValidationProblemDetails>(400)]
[ProducesResponseType<ProblemDetails>(401)]
public sealed class ReportsController(ReportService reports) : AuthenticatedController
{
    [HttpGet("summary")]
    public async Task<ActionResult<SummaryResponse>> Summary(
        [FromQuery, Required] DateOnly? from, [FromQuery, Required] DateOnly? to, CancellationToken cancellationToken) =>
        await reports.SummarizeAsync(UserId, from!.Value, to!.Value, cancellationToken);
}
