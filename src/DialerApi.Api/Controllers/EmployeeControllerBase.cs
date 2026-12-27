using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace DialerApi.Api.Controllers;

public abstract class EmployeeControllerBase : ControllerBase
{
    protected int EmployeeKey => int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var value)
        ? value
        : throw new UnauthorizedAccessException("Employee identity is missing.");

    protected ActionResult? RejectImpersonation(int suppliedUserKey) => suppliedUserKey == EmployeeKey
        ? null
        : Forbid();
}
