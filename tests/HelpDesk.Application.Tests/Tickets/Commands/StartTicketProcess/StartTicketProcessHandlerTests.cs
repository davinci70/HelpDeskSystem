using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.Tickets.Commands.StartTicketProcess;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.Tickets.Commands.StartTicketProcess;

public sealed class StartTicketProcessHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenTicketDoesNotExist()
    {
        // Arrange
        await using var context = CreateContext();

        var handler = CreateHandler(context, userId: 2, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new StartTicketProcessCommand(TicketId: 999),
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

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, userId: 3, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new StartTicketProcessCommand(TicketId: ticket.Id),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Status.Should().Be(TicketStatus.Open);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotAssigned_WhenTicketHasNoAssignee()
    {
        // Arrange
        await using var context = CreateContext();

        var ticket = CreateTicket(createdByUserId: 1);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, userId: 2, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new StartTicketProcessCommand(TicketId: ticket.Id),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.NotAssigned);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Status.Should().Be(TicketStatus.Open);
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotStart_WhenTicketIsNotOpen()
    {
        // Arrange
        await using var context = CreateContext();

        var ticket = CreateTicket(createdByUserId: 1);
        ticket.Assign(userId: 2, actionByUserId: 1);
        ticket.StartProgress(actionByUserId: 2);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, userId: 2, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new StartTicketProcessCommand(TicketId: ticket.Id),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.CannotStart);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Status.Should().Be(TicketStatus.InProgress);
    }

    [Fact]
    public async Task Handle_ShouldStartTicket_WhenTicketIsOpenAndAssigned()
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
            new StartTicketProcessCommand(TicketId: ticket.Id),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Status.Should().Be(TicketStatus.InProgress);
    }

    private static StartTicketProcessHandler CreateHandler(
        TestApplicationDbContext context,
        int userId,
        UserRole role)
    {
        var currentUser = new Mock<ICurrentUserService>();

        currentUser.Setup(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.Role).Returns(role.ToString());

        return new StartTicketProcessHandler(context, currentUser.Object);
    }

    private static Ticket CreateTicket(int createdByUserId) =>
        Ticket.Create(
            "Test Ticket",
            "Test Description",
            categoryId: 1,
            TicketPriority.Medium,
            createdByUserId);

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }
}
