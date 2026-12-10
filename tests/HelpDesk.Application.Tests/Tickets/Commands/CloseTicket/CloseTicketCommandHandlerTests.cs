using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.Tickets.Commands.CloseTicket;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.Tickets.Commands.CloseTicket;

public sealed class CloseTicketCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenTicketDoesNotExist()
    {
        // Arrange
        await using var context = CreateContext();

        var handler = CreateHandler(context, userId: 2, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new CloseTicketCommand(TicketId: 999),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);
    }

    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenTheTicketIsAssignedToAnotherAgent()
    {
        // Arrange
        await using var context = CreateContext();

        var ticket = CreateTicket(createdByUserId: 1);
        ticket.Assign(userId: 2, actionByUserId: 1);
        ticket.StartProgress(actionByUserId: 2);
        ticket.Resolve(actionByUserId: 2);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, userId: 3, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new CloseTicketCommand(TicketId: ticket.Id),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Status.Should().Be(TicketStatus.Resolved);
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotClose_WhenTicketIsNotResolved()
    {
        // Arrange
        await using var context = CreateContext();

        var ticket = CreateTicket(createdByUserId: 1);
        ticket.Assign(userId: 2, actionByUserId: 1);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, userId: 2, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new CloseTicketCommand(TicketId: ticket.Id),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.CannotClose);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Status.Should().Be(TicketStatus.Open);
    }

    [Fact]
    public async Task Handle_ShouldCloseTicket_WhenTicketIsResolved()
    {
        // Arrange
        await using var context = CreateContext();

        var ticket = CreateTicket(createdByUserId: 1);
        ticket.Assign(userId: 2, actionByUserId: 1);
        ticket.StartProgress(actionByUserId: 2);
        ticket.Resolve(actionByUserId: 2);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, userId: 2, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new CloseTicketCommand(TicketId: ticket.Id),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Status.Should().Be(TicketStatus.Closed);
    }

    private static CloseTicketCommandHandler CreateHandler(
        TestApplicationDbContext context,
        int userId,
        UserRole role)
    {
        var currentUser = new Mock<ICurrentUserService>();

        currentUser.Setup(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.Role).Returns(role.ToString());

        return new CloseTicketCommandHandler(context, currentUser.Object);
    }

    private static Ticket CreateTicket(int createdByUserId) =>
        Ticket.Create(
            "Test Ticket",
            "Test Description",
            categoryId: 1,
            TicketPriority.High,
            createdByUserId);

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }
}
