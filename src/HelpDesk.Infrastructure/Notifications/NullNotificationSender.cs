namespace HelpDesk.Infrastructure.Notifications;

/// <summary>
/// Registered when Firebase credentials are not configured. Push notifications are
/// skipped instead of preventing the API from starting.
/// </summary>
public sealed class NullNotificationSender : INotificationSender
{
    public Task SendAsync(
        string token,
        string title,
        string body,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
