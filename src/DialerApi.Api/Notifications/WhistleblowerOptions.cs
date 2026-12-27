namespace DialerApi.Api.Notifications;

public sealed class WhistleblowerOptions
{
    public const string SectionName = "Whistleblower";
    public string SmtpHost { get; init; } = string.Empty;
    public int SmtpPort { get; init; } = 587;
    public string UserName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string FromAddress { get; init; } = string.Empty;
    public string[] Recipients { get; init; } = [];
    public bool EnableSsl { get; init; } = true;
}
