using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DialerApi.Api.Data;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DialerApi.Api.Auth;

public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public IssuedToken Issue(EmployeeIdentity employee, string deviceId)
    {
        var now = clock.GetUtcNow();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(_options.TimeZoneId);
        var localNow = TimeZoneInfo.ConvertTime(now, zone);
        var nextLocalMidnight = localNow.Date.AddDays(1);
        var expiresAt = TimeZoneInfo.ConvertTimeToUtc(nextLocalMidnight, zone);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, employee.UserKey.ToString()),
            new Claim("name", employee.EmployeeName),
            new Claim("username", employee.UserName),
            new Claim(ClaimTypes.Role, employee.RoleId.ToString()),
            new Claim("device_hash", DeviceIdentity.Hash(deviceId)),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            _options.Issuer, _options.Audience, claims, now.UtcDateTime, expiresAt, credentials);
        return new IssuedToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
