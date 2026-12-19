using FinanceTracker.Api.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FinanceTracker.Api.Features.Accounts;

[ApiController]
[Route("api/demo")]
public sealed class DemoController(DemoSessionService sessions) : AuthenticatedController
{
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(CredentialRateLimiting.Policy)]
    [ProducesResponseType<LoginResponse>(200)]
    [ProducesResponseType<ProblemDetails>(429)]
    public async Task<ActionResult<LoginResponse>> Start(CancellationToken cancellationToken) =>
        await sessions.StartAsync(cancellationToken);

    [HttpDelete]
    [Authorize]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(401)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<IActionResult> End(CancellationToken cancellationToken)
    {
        await sessions.EndAsync(UserId, cancellationToken);
        return NoContent();
    }
}
