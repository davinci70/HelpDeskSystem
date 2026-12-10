using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.TicketComments.Commands.UpdateTicketComment;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.TicketComments.Commands.UpdateTicketComment;

public sealed class UpdateTicketCommentCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenTheTicketIsAssignedToAnotherAgent()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        ticket.Assign(users.AgentId, actionByUserId: users.AdminId);
        var comment = ticket.AddComment("Original comment", users.AgentId, isInternal: true);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.SecondAgentId, UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommentCommand(ticket.Id, comment.Id, "Hijacked"),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);

        var stored = await context.TicketComments.SingleAsync(c => c.Id == comment.Id);
        stored.Content.Should().Be("Original comment");
    }

    [Fact]
    public async Task Handle_ShouldReturnCommentAccessDenied_WhenTheCommentIsNotTheirs()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        ticket.Assign(users.AgentId, actionByUserId: users.AdminId);
        var comment = ticket.AddComment("Written by the customer", users.CustomerId, isInternal: false);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.AgentId, UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommentCommand(ticket.Id, comment.Id, "Edited by the agent"),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketCommentErrors.CommentAccessDenied);

        var stored = await context.TicketComments.SingleAsync(c => c.Id == comment.Id);
        stored.Content.Should().Be("Written by the customer");
    }

    [Fact]
    public async Task Handle_ShouldUpdateTheComment_WhenTheAgentWroteIt()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        ticket.Assign(users.AgentId, actionByUserId: users.AdminId);
        var comment = ticket.AddComment("First draft", users.AgentId, isInternal: true);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.AgentId, UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommentCommand(ticket.Id, comment.Id, "Second draft"),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Content.Should().Be("Second draft");

        var stored = await context.TicketComments.SingleAsync(c => c.Id == comment.Id);
        stored.Content.Should().Be("Second draft");
        stored.UpdatedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_ShouldUpdateTheComment_WhenTheCustomerWroteItOnTheirOwnTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        var comment = ticket.AddComment("Typo here", users.CustomerId, isInternal: false);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.CustomerId, UserRole.Customer);

        // Act
        var result = await handler.Handle(
            new UpdateTicketCommentCommand(ticket.Id, comment.Id, "Fixed"),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.TicketComments.SingleAsync(c => c.Id == comment.Id);
        stored.Content.Should().Be("Fixed");
    }

    private static UpdateTicketCommentCommandHandler CreateHandler(
        TestApplicationDbContext context,
        int userId,
        UserRole role)
    {
        var currentUser = new Mock<ICurrentUserService>();

        currentUser.Setup(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.Role).Returns(role.ToString());

        return new UpdateTicketCommentCommandHandler(context, currentUser.Object);
    }

    private static Ticket CreateTicket(int createdByUserId) =>
        Ticket.Create(
            "Test Ticket",
            "Test Description",
            categoryId: 1,
            TicketPriority.Medium,
            createdByUserId);

    private static async Task<SeededUsers> SeedUsers(TestApplicationDbContext context)
    {
        var admin = User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin);
        var agent = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);
        var secondAgent = User.Create("Mona Agent", "mona@test.com", "hashed-password", UserRole.Agent);
        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");

        context.Users.AddRange(admin, agent, secondAgent, customer);
        await context.SaveChangesAsync();

        return new SeededUsers(admin.Id, agent.Id, secondAgent.Id, customer.Id);
    }

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }

    private sealed record SeededUsers(int AdminId, int AgentId, int SecondAgentId, int CustomerId);
}
