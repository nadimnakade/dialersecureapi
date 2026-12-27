namespace DialerApi.Api.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; init; } = "DialerApi";
    public string Audience { get; init; } = "DialerMobileApp";
    public string SigningKey { get; init; } = string.Empty;
    public string TimeZoneId { get; init; } = "India Standard Time";
}
