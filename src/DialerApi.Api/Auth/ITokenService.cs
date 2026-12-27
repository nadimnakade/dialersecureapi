using DialerApi.Api.Data;

namespace DialerApi.Api.Auth;

public interface ITokenService
{
    IssuedToken Issue(EmployeeIdentity employee, string deviceId);
}

public sealed record IssuedToken(string AccessToken, DateTimeOffset ExpiresAt);
