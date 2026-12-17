using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace FinanceTracker.Api.Api;

public abstract class AuthenticatedController : Microsoft.AspNetCore.Mvc.ControllerBase
{
    protected Guid UserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}
