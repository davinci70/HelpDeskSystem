using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.Tickets.Commands.ReopenTicket;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.Tickets.Commands.ReopenTicket;

public sealed class ReopenTicketCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenTicketDoesNotExist()
    {
        // Arrange
        await using var context = CreateContext();

        var handler = CreateHandler(context, userId: 2, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new ReopenTicketCommand(TicketId: 999),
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

        var ticket = CreateClosedTicket(createdByUserId: 1, assigneeId: 2);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, userId: 3, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new ReopenTicketCommand(TicketId: ticket.Id),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Status.Should().Be(TicketStatus.Closed);
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotReopen_WhenTicketIsNotClosed()
    {
        // Arrange
        await using var context = CreateContext();

        var ticket = Ticket.Create(
            "Test Ticket",
            "Test Description",
            categoryId: 1,
            TicketPriority.Medium,
            createdByUserId: 1);

        ticket.Assign(userId: 2, actionByUserId: 1);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, userId: 2, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new ReopenTicketCommand(TicketId: ticket.Id),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.CannotReopen);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Status.Should().Be(TicketStatus.Open);
    }

    [Fact]
    public async Task Handle_ShouldReopenTicket_WhenTicketIsClosed()
    {
        // Arrange
        await using var context = CreateContext();

        var ticket = CreateClosedTicket(createdByUserId: 1, assigneeId: 2);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, userId: 2, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new ReopenTicketCommand(TicketId: ticket.Id),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Status.Should().Be(TicketStatus.Open);
    }

    private static Ticket CreateClosedTicket(int createdByUserId, int assigneeId)
    {
        var ticket = Ticket.Create(
            "Test Ticket",
            "Test Description",
            categoryId: 1,
            TicketPriority.High,
            createdByUserId);

        ticket.Assign(assigneeId, actionByUserId: 1);
        ticket.StartProgress(actionByUserId: assigneeId);
        ticket.Resolve(actionByUserId: assigneeId);
        ticket.Close(actionByUserId: assigneeId);

        return ticket;
    }

    private static ReopenTicketCommandHandler CreateHandler(
        TestApplicationDbContext context,
        int userId,
        UserRole role)
    {
        var currentUser = new Mock<ICurrentUserService>();

        currentUser.Setup(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.Role).Returns(role.ToString());

        return new ReopenTicketCommandHandler(context, currentUser.Object);
    }

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }
}
