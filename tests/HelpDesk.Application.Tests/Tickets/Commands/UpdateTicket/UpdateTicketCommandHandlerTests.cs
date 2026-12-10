using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.Tickets.Commands.UpdateTicket;
using HelpDesk.Domain.Entities;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.Tickets.Commands.UpdateTicket;

public sealed class UpdateTicketCommandHandlerTests
{
    private const int CategoryId = 1;

    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenTicketDoesNotExist()
    {
        // Arrange
        await using var context = CreateContext();

        var handler = CreateHandler(context, userId: 1, role: nameof(UserRole.Admin));

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommand(999, "Title", "Description", TicketPriority.Low, CategoryId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);
    }

    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenCustomerUpdatesAnotherCustomersTicket()
    {
        // Arrange
        await using var context = CreateContext();

        var owner = User.Create("Sara Customer", "sara@test.com", "hashed-password");
        var stranger = User.Create("Youssef Customer", "youssef@test.com", "hashed-password");

        context.Users.AddRange(owner, stranger);
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Original title", "Original description", CategoryId, TicketPriority.Low, owner.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, stranger.Id, nameof(UserRole.Customer));

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommand(ticket.Id, "Hijacked", "Hijacked description", TicketPriority.High, CategoryId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Title.Should().Be("Original title");
        stored.Priority.Should().Be(TicketPriority.Low);
    }

    [Fact]
    public async Task Handle_ShouldUpdateTheTicket_WhenCustomerUpdatesTheirOwnTicket()
    {
        // Arrange
        await using var context = CreateContext();

        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");

        context.Users.Add(customer);
        context.Categories.Add(Category.Create("Hardware"));
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Original title", "Original description", CategoryId, TicketPriority.Low, customer.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, customer.Id, nameof(UserRole.Customer));

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommand(ticket.Id, "Updated title", "Updated description", TicketPriority.High, CategoryId),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Title.Should().Be("Updated title");
        stored.Description.Should().Be("Updated description");
        stored.Priority.Should().Be(TicketPriority.High);
    }

    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenAgentUpdatesAnUnassignedTicket()
    {
        // Arrange
        await using var context = CreateContext();

        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");
        var agent = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);

        context.Users.AddRange(customer, agent);
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Original title", "Original description", CategoryId, TicketPriority.Low, customer.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, agent.Id, nameof(UserRole.Agent));

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommand(ticket.Id, "Updated", "Updated description", TicketPriority.High, CategoryId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Title.Should().Be("Original title");
    }

    [Fact]
    public async Task Handle_ShouldUpdateTheTicket_WhenTheAgentIsTheAssignee()
    {
        // Arrange
        await using var context = CreateContext();

        var admin = User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin);
        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");
        var agent = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);

        context.Users.AddRange(admin, customer, agent);
        context.Categories.Add(Category.Create("Hardware"));
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Original title", "Original description", CategoryId, TicketPriority.Low, customer.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        ticket.Assign(agent.Id, admin.Id);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, agent.Id, nameof(UserRole.Agent));

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommand(ticket.Id, "Updated by agent", "Updated description", TicketPriority.Medium, CategoryId),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Title.Should().Be("Updated by agent");
        stored.Priority.Should().Be(TicketPriority.Medium);
    }

    [Fact]
    public async Task Handle_ShouldUpdateAnyTicket_WhenTheCallerIsAnAdmin()
    {
        // Arrange
        await using var context = CreateContext();

        var admin = User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin);
        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");

        context.Users.AddRange(admin, customer);
        context.Categories.Add(Category.Create("Hardware"));
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Original title", "Original description", CategoryId, TicketPriority.Low, customer.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, admin.Id, nameof(UserRole.Admin));

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommand(ticket.Id, "Updated by admin", "Updated description", TicketPriority.High, CategoryId),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Title.Should().Be("Updated by admin");
    }

    [Fact]
    public async Task Handle_ShouldReturnCategoryNotFound_WhenTheCategoryDoesNotExist()
    {
        // Arrange
        await using var context = CreateContext();

        var admin = User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin);

        context.Users.Add(admin);
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Original title", "Original description", CategoryId, TicketPriority.Low, admin.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, admin.Id, nameof(UserRole.Admin));

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommand(ticket.Id, "Updated", "Updated description", TicketPriority.Low, 999),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(CategoryErrors.CategoryNotFound);
    }

    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenAnAgentUpdatesATicketAssignedToAnotherAgent()
    {
        // Arrange
        await using var context = CreateContext();

        var admin = User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin);
        var owner = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);
        var stranger = User.Create("Mona Agent", "mona@test.com", "hashed-password", UserRole.Agent);

        context.Users.AddRange(admin, owner, stranger);
        context.Categories.Add(Category.Create("Hardware"));
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Original title", "Original description", CategoryId, TicketPriority.Low, admin.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        ticket.Assign(owner.Id, admin.Id);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, stranger.Id, nameof(UserRole.Agent));

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommand(ticket.Id, "Hijacked", "Hijacked description", TicketPriority.High, CategoryId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Title.Should().Be("Original title");
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotEditClosed_WhenTheTicketIsClosed()
    {
        // Arrange
        await using var context = CreateContext();

        var admin = User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin);

        context.Users.Add(admin);
        context.Categories.Add(Category.Create("Hardware"));
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Original title", "Original description", CategoryId, TicketPriority.Low, admin.Id);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        ticket.Assign(admin.Id, admin.Id);
        ticket.StartProgress(admin.Id);
        ticket.Resolve(admin.Id);
        ticket.Close(admin.Id);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, admin.Id, nameof(UserRole.Admin));

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommand(ticket.Id, "Edited anyway", "Edited description", TicketPriority.High, CategoryId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.CannotEditClosed);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.Title.Should().Be("Original title");
        stored.Status.Should().Be(TicketStatus.Closed);
    }

    private static UpdateTicketCommandHandler CreateHandler(
        TestApplicationDbContext context,
        int userId,
        string role)
    {
        var currentUser = new Mock<ICurrentUserService>();

        currentUser.Setup(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.Role).Returns(role);

        return new UpdateTicketCommandHandler(context, currentUser.Object);
    }

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }
}
