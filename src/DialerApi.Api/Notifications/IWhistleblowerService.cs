namespace DialerApi.Api.Notifications;

public interface IWhistleblowerService
{
    Task SendAsync(string employeeName, string message, CancellationToken cancellationToken);
}
