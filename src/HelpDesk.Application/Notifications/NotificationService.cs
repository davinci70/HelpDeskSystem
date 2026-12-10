using HelpDesk.Application.Common.Exceptions;
using Microsoft.Extensions.Logging;

namespace HelpDesk.Application.Notifications;

/// <summary>
/// Push is best effort. It runs inside the same transaction as the ticket write, so a failure here
/// must never take the write down with it: a device that is gone is deactivated, and any other
/// failure is logged while the ticket change still commits.
/// </summary>
public class NotificationService(
    IApplicationDbContext context,
    INotificationSender notificationSender,
    ILogger<NotificationService> logger) : INotificationService
{
    private readonly IApplicationDbContext _context = context;
    private readonly INotificationSender _notificationSender = notificationSender;
    private readonly ILogger<NotificationService> _logger = logger;

    public async Task SendToUserAsync(int userId, string title, string body, CancellationToken cancellationToken = default)
    {
        var devices = await _context.UserNotificationDevices
            .Where(x => x.UserId == userId && x.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var device in devices)
        {
            try
            {
                await _notificationSender.SendAsync(device.FcmToken, title, body, cancellationToken);
            }
            catch (InvalidNotificationDeviceException)
            {
                device.Deactivate();
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Push notification to device {DeviceId} failed. The change itself is kept.",
                    device.Id);
            }
        }
    }
}
