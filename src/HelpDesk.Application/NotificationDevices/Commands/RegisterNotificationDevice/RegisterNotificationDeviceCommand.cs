namespace HelpDesk.Application.NotificationDevices.Commands.RegisterNotificationDevice;

/// <summary>
/// The body of <c>POST /api/NotificationDevices</c>.
/// </summary>
/// <param name="FcmToken">The Firebase registration token of the device, at most 500 characters.</param>
public sealed record RegisterNotificationDeviceCommand(string FcmToken) : ICommand;