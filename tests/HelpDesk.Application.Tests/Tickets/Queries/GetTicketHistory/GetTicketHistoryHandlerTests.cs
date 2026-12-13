using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.Tickets.Queries.GetTicketHistory;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.Tickets.Queries.GetTicketHistory;

public sealed class GetTicketHistoryHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenTicketDoesNotExist()
    {
        // Arrange
        await using var context = CreateContext();

        var handler = new GetTicketHistoryHandler(
            context,
            CreateCurrentUserService(userId: 1, role: nameof(UserRole.Admin)).Object);

        // Act
        var result = await handler.Handle(new GetTicketHistoryQuery(999), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);
    }

    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenCustomerAsksForAnotherCustomersTicket()
    {
        // Arrange
        await using var context = CreateContext();

        var owner = User.Create("Owner", "owner@test.com", "hashed-password");
        var stranger = User.Create("Stranger", "stranger@test.com", "hashed-password");

        context.Users.AddRange(owner, stranger);
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Test Ticket", "Test Description", 1, TicketPriority.Medium, owner.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        context.TicketHistories.Add(TicketHistory.Created(ticket.Id, owner.Id));
        await context.SaveChangesAsync();

        var handler = new GetTicketHistoryHandler(
            context,
            CreateCurrentUserService(stranger.Id, nameof(UserRole.Customer)).Object);

        // Act
        var result = await handler.Handle(new GetTicketHistoryQuery(ticket.Id), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);
    }

    [Fact]
    public async Task Handle_ShouldReturnHistoryInOrder_WhenCustomerAsksForTheirOwnTicket()
    {
        // Arrange
        await using var context = CreateContext();

        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");
        var agent = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);

        context.Users.AddRange(customer, agent);
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Test Ticket", "Test Description", 1, TicketPriority.Medium, customer.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var created = TicketHistory.Created(ticket.Id, customer.Id);
        var assigned = TicketHistory.Assigned(ticket.Id, "Omar Agent", agent.Id);

        context.TicketHistories.Add(created);
        await context.SaveChangesAsync();
        context.TicketHistories.Add(assigned);
        await context.SaveChangesAsync();

        var handler = new GetTicketHistoryHandler(
            context,
            CreateCurrentUserService(customer.Id, nameof(UserRole.Customer)).Object);

        // Act
        var result = await handler.Handle(new GetTicketHistoryQuery(ticket.Id), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var history = result.Value;

        history.Should().HaveCount(2);
        history.Select(x => x.Type).Should().Equal(
            nameof(TicketHistoryType.Created),
            nameof(TicketHistoryType.Assigned));
        history[0].Description.Should().Be("Ticket created.");
        history[0].ActionByUserFullName.Should().Be("Sara Customer");
        history[1].ActionByUserFullName.Should().Be("Omar Agent");
        history[1].TicketId.Should().Be(ticket.Id);

        // The response field is CreatedAtUtc while the entity property is CreatedAt, so a projection
        // that keeps the entity name maps nothing and leaves every row at default(DateTime). Pin the
        // value to the rows that were stored, not just to "not the default".
        history[0].CreatedAtUtc.Should().Be(created.CreatedAt);
        history[1].CreatedAtUtc.Should().Be(assigned.CreatedAt);
        history.Should().OnlyContain(entry => entry.CreatedAtUtc != default);
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyHistory_WhenNothingHasHappenedYet()
    {
        // Arrange
        await using var context = CreateContext();

        var admin = User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin);

        context.Users.Add(admin);
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Test Ticket", "Test Description", 1, TicketPriority.Low, admin.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = new GetTicketHistoryHandler(
            context,
            CreateCurrentUserService(admin.Id, nameof(UserRole.Admin)).Object);

        // Act
        var result = await handler.Handle(new GetTicketHistoryQuery(ticket.Id), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_ShouldReturnTheHistory_WhenAgentAsksForAnUnassignedTicket()
    {
        // Arrange
        await using var context = CreateContext();

        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");
        var agent = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);

        context.Users.AddRange(customer, agent);
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Test Ticket", "Test Description", 1, TicketPriority.Medium, customer.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        context.TicketHistories.Add(TicketHistory.Created(ticket.Id, customer.Id));
        await context.SaveChangesAsync();

        var handler = new GetTicketHistoryHandler(
            context,
            CreateCurrentUserService(agent.Id, nameof(UserRole.Agent)).Object);

        // Act
        var result = await handler.Handle(new GetTicketHistoryQuery(ticket.Id), CancellationToken.None);

        // Assert: an agent may read the queue, so the history of an unassigned ticket is open to them.
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle();
    }

    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenAgentAsksForATicketAssignedToAnotherAgent()
    {
        // Arrange
        await using var context = CreateContext();

        var admin = User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin);
        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");
        var owner = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);
        var stranger = User.Create("Mona Agent", "mona@test.com", "hashed-password", UserRole.Agent);

        context.Users.AddRange(admin, customer, owner, stranger);
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Test Ticket", "Test Description", 1, TicketPriority.Medium, customer.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        ticket.Assign(owner.Id, admin.Id);
        await context.SaveChangesAsync();

        context.TicketHistories.Add(TicketHistory.Created(ticket.Id, customer.Id));
        await context.SaveChangesAsync();

        var handler = new GetTicketHistoryHandler(
            context,
            CreateCurrentUserService(stranger.Id, nameof(UserRole.Agent)).Object);

        // Act
        var result = await handler.Handle(new GetTicketHistoryQuery(ticket.Id), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);
    }

    [Fact]
    public async Task Handle_ShouldExposeTheCommentLink_WhenTheEventCameFromAComment()
    {
        // Arrange
        await using var context = CreateContext();

        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");
        var agent = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);

        context.Users.AddRange(customer, agent);
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Test Ticket", "Test Description", 1, TicketPriority.Medium, customer.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        ticket.Assign(agent.Id, agent.Id);
        await context.SaveChangesAsync();

        context.TicketHistories.Add(TicketHistory.CommentAdded(ticket.Id, commentId: 42, agent.Id));
        await context.SaveChangesAsync();

        var handler = new GetTicketHistoryHandler(
            context,
            CreateCurrentUserService(agent.Id, nameof(UserRole.Agent)).Object);

        // Act
        var result = await handler.Handle(new GetTicketHistoryQuery(ticket.Id), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle();

        var entry = result.Value[0];

        entry.Type.Should().Be(nameof(TicketHistoryType.CommentAdded));
        entry.TicketCommentId.Should().Be(42);
    }

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }

    private static Mock<ICurrentUserService> CreateCurrentUserService(int userId, string role)
    {
        var mock = new Mock<ICurrentUserService>();

        mock.Setup(x => x.UserId).Returns(userId);
        mock.Setup(x => x.Role).Returns(role);

        return mock;
    }
}
