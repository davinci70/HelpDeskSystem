using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.TicketComments.Commands.DeleteTicketComment;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.TicketComments.Commands.DeleteTicketComment;

public sealed class DeleteTicketCommentCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenTheTicketIsAssignedToAnotherAgent()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        ticket.Assign(users.AgentId, actionByUserId: users.AdminId);
        var comment = ticket.AddComment("Internal note", users.AgentId, isInternal: true);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.SecondAgentId, UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new DeleteTicketCommentCommand(ticket.Id, comment.Id),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);

        var stored = await context.TicketComments.SingleAsync(c => c.Id == comment.Id);
        stored.DeletedAtUtc.Should().BeNull();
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
            new DeleteTicketCommentCommand(ticket.Id, comment.Id),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketCommentErrors.CommentAccessDenied);

        var stored = await context.TicketComments.SingleAsync(c => c.Id == comment.Id);
        stored.DeletedAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ShouldDeleteTheComment_WhenTheAgentWroteIt()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        ticket.Assign(users.AgentId, actionByUserId: users.AdminId);
        var comment = ticket.AddComment("Internal note", users.AgentId, isInternal: true);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.AgentId, UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new DeleteTicketCommentCommand(ticket.Id, comment.Id),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.TicketComments.SingleAsync(c => c.Id == comment.Id);
        stored.DeletedAtUtc.Should().NotBeNull();
        stored.DeletedByUserId.Should().Be(users.AgentId);
    }

    private static DeleteTicketCommentCommandHandler CreateHandler(
        TestApplicationDbContext context,
        int userId,
        UserRole role)
    {
        var currentUser = new Mock<ICurrentUserService>();

        currentUser.Setup(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.Role).Returns(role.ToString());

        return new DeleteTicketCommentCommandHandler(context, currentUser.Object);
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
