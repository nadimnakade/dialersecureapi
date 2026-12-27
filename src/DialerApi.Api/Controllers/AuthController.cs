using System.ComponentModel.DataAnnotations;
using DialerApi.Api.Auth;
using DialerApi.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DialerApi.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IEmployeeRepository employees, ITokenService tokens) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    [HttpPost("/api/v2/auth/login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var deviceId = request.EffectiveDeviceId;
        if (string.IsNullOrWhiteSpace(deviceId))
            return BadRequest(Problem("UUID or DeviceId is required.", statusCode: 400, title: "Invalid login request"));

        var employee = await employees.ValidateLoginAsync(
            request.UserName.Trim(), request.Password, deviceId, request.EffectiveLoginType, cancellationToken);
        if (employee is null)
            return Unauthorized(Problem("Invalid credentials or unregistered device.", statusCode: 401, title: "Login failed"));
        if (!await employees.IsActiveAsync(employee.UserKey, cancellationToken))
            return StatusCode(403, Problem("This employee account is inactive.", statusCode: 403, title: "Account inactive"));
        var token = tokens.Issue(employee, deviceId);
        return Ok(LoginResponse.From(employee, token.AccessToken, token.ExpiresAt));
    }

    [Authorize]
    [HttpGet("status")]
    [HttpGet("/api/v2/auth/status")]
    public IActionResult Status() => Ok(new { isActive = true });
}

public sealed class LoginRequest
{
    [Required, MaxLength(100)] public required string UserName { get; init; }
    [Required, MaxLength(200)] public required string Password { get; init; }
    [MaxLength(200)] public string? UUID { get; init; }
    [MaxLength(30)] public string? Type { get; init; }
    [MaxLength(200)] public string? DeviceId { get; init; }
    [MaxLength(30)] public string? LoginType { get; init; }

    public string EffectiveDeviceId => (DeviceId ?? UUID ?? string.Empty).Trim();
    public string EffectiveLoginType => (LoginType ?? Type ?? "Login").Trim();
}

public sealed record LoginResponse(
    int Key,
    int EmployeeNumber,
    string EmployeeName,
    string UserName,
    long DesignationId,
    string Designation,
    long RoleId,
    string Role,
    string SessionToken,
    string AccessToken,
    DateTimeOffset ExpiresAt,
    EmployeeIdentity Employee)
{
    public static LoginResponse From(EmployeeIdentity employee, string accessToken, DateTimeOffset expiresAt) =>
        new(employee.UserKey, employee.EmployeeNumber, employee.EmployeeName, employee.UserName,
            employee.DesignationId, employee.Designation, employee.RoleId, employee.Role,
            accessToken, accessToken, expiresAt, employee);
}
