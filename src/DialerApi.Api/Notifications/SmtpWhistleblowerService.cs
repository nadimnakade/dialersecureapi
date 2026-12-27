using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace DialerApi.Api.Notifications;

public sealed class SmtpWhistleblowerService(IOptions<WhistleblowerOptions> options) : IWhistleblowerService
{
    private readonly WhistleblowerOptions _options = options.Value;

    public async Task SendAsync(string employeeName, string message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.SmtpHost)
            || string.IsNullOrWhiteSpace(_options.FromAddress)
            || _options.Recipients.Length == 0)
            throw new InvalidOperationException("Whistleblower email is not configured.");

        using var mail = new MailMessage
        {
            From = new MailAddress(_options.FromAddress),
            Subject = $"Whistle Blower - {employeeName}",
            Body = message,
            IsBodyHtml = false
        };
        foreach (var recipient in _options.Recipients) mail.To.Add(recipient);
        using var client = new SmtpClient(_options.SmtpHost, _options.SmtpPort)
        {
            EnableSsl = _options.EnableSsl,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(_options.UserName, _options.Password)
        };
        cancellationToken.ThrowIfCancellationRequested();
        await client.SendMailAsync(mail, cancellationToken);
    }
}
