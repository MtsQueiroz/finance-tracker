using FinanceTracker.Api.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FinanceTracker.Api.Features.Accounts;

[ApiController]
[Route("api/auth")]
[ProducesResponseType<ValidationProblemDetails>(400)]
[ProducesResponseType<ProblemDetails>(429)]
public sealed class AuthController(AccountService accounts) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(CredentialRateLimiting.Policy)]
    [ProducesResponseType<UserResponse>(201)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<UserResponse>> Register(
        RegisterRequest request, CancellationToken cancellationToken) =>
        Created("/api/users/me", await accounts.RegisterAsync(request, cancellationToken));

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(CredentialRateLimiting.Policy)]
    [ProducesResponseType<LoginResponse>(200)]
    [ProducesResponseType<ProblemDetails>(401)]
    public async Task<ActionResult<LoginResponse>> Login(
        LoginRequest request, CancellationToken cancellationToken) =>
        await accounts.LoginAsync(request, cancellationToken);
}

[ApiController]
[Authorize]
[Route("api/users/me")]
[ProducesResponseType<ProblemDetails>(403)]
[ProducesResponseType<ProblemDetails>(401)]
[ProducesResponseType<ValidationProblemDetails>(400)]
[ProducesResponseType<ProblemDetails>(409)]
[ProducesResponseType<ProblemDetails>(429)]
public sealed class UsersController(AccountService accounts) : AuthenticatedController
{
    [HttpGet]
    public async Task<ActionResult<UserResponse>> Get(CancellationToken cancellationToken) =>
        await accounts.GetAsync(UserId, cancellationToken);

    [HttpPut]
    [EnableRateLimiting(CredentialRateLimiting.Policy)]
    public async Task<ActionResult<UserResponse>> Update(
        UpdateProfileRequest request, CancellationToken cancellationToken) =>
        await accounts.UpdateAsync(UserId, request, cancellationToken);

    [HttpPut("password")]
    [EnableRateLimiting(CredentialRateLimiting.Policy)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await accounts.ChangePasswordAsync(UserId, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete]
    [EnableRateLimiting(CredentialRateLimiting.Policy)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(
        [FromBody] DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        await accounts.DeleteAsync(UserId, request, cancellationToken);
        return NoContent();
    }
}
