using FluentAssertions;
using HelpDesk.Application.Common.Exceptions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Notifications;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Domain.Entities.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace HelpDesk.Application.Tests.Notifications;

public sealed class NotificationServiceTests
{
    [Fact]
    public async Task SendToUserAsync_ShouldNotThrow_WhenTheSenderFails()
    {
        await using var context = CreateContext();

        context.UserNotificationDevices.Add(UserNotificationDevice.Create(userId: 7, "device-token"));
        await context.SaveChangesAsync();

        var sender = new Mock<INotificationSender>();
        sender
            .Setup(x => x.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Firebase is down"));

        var service = new NotificationService(context, sender.Object, Mock.Of<ILogger<NotificationService>>());

        var send = async () => await service.SendToUserAsync(7, "Ticket updated", "Body");

        await send.Should().NotThrowAsync();

        // The device is still active: only a dead token deactivates one.
        var stored = await context.UserNotificationDevices.SingleAsync();
        stored.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task SendToUserAsync_ShouldDeactivateTheDevice_WhenItsTokenIsNoLongerValid()
    {
        await using var context = CreateContext();

        context.UserNotificationDevices.Add(UserNotificationDevice.Create(userId: 7, "dead-token"));
        await context.SaveChangesAsync();

        var sender = new Mock<INotificationSender>();
        sender
            .Setup(x => x.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidNotificationDeviceException());

        var service = new NotificationService(context, sender.Object, Mock.Of<ILogger<NotificationService>>());

        await service.SendToUserAsync(7, "Ticket updated", "Body");

        var stored = await context.UserNotificationDevices.SingleAsync();
        stored.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task SendToUserAsync_ShouldSkipUsersWithoutActiveDevices()
    {
        await using var context = CreateContext();

        var sender = new Mock<INotificationSender>();

        var service = new NotificationService(context, sender.Object, Mock.Of<ILogger<NotificationService>>());

        await service.SendToUserAsync(7, "Ticket updated", "Body");

        sender.Verify(
            x => x.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }
}
