using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.TicketComments.Commands.CreateTicketComment;
using HelpDesk.Application.TicketComments.Commands.DeleteTicketComment;
using HelpDesk.Application.TicketComments.Commands.UpdateTicketComment;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.TicketComments.Commands;

/// <summary>
/// A closed ticket is read-only, so all three comment writes answer with a typed failure instead of
/// letting the aggregate throw.
/// </summary>
public sealed class ClosedTicketCommentTests
{
    [Fact]
    public async Task Create_ShouldReturnCannotCommentOnClosedTicket()
    {
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var handler = new CreateTicketCommentCommandHandler(context, CreateCurrentUser(seeded.AgentId, UserRole.Agent));

        var result = await handler.Handle(
            new CreateTicketCommentCommand(seeded.ClosedTicketId, "One more thing", IsInternal: false),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketCommentErrors.CannotCommentOnClosedTicket);
        (await context.TicketComments.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Update_ShouldReturnCannotEditCommentOnClosedTicket()
    {
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var handler = new UpdateTicketCommentCommandHandler(context, CreateCurrentUser(seeded.AgentId, UserRole.Agent));

        var result = await handler.Handle(
            new UpdateTicketCommentCommand(seeded.ClosedTicketId, seeded.CommentId, "Rewritten"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketCommentErrors.CannotEditCommentOnClosedTicket);

        var stored = await context.TicketComments.SingleAsync(c => c.Id == seeded.CommentId);
        stored.Content.Should().Be("The original comment");
    }

    [Fact]
    public async Task Delete_ShouldReturnCannotDeleteCommentOnClosedTicket()
    {
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var handler = new DeleteTicketCommentCommandHandler(context, CreateCurrentUser(seeded.AgentId, UserRole.Agent));

        var result = await handler.Handle(
            new DeleteTicketCommentCommand(seeded.ClosedTicketId, seeded.CommentId),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketCommentErrors.CannotDeleteCommentOnClosedTicket);
    }

    [Fact]
    public async Task Reopen_ShouldMakeTheTicketWritableAgain()
    {
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var handler = new CreateTicketCommentCommandHandler(context, CreateCurrentUser(seeded.AgentId, UserRole.Agent));

        // The way out of a closed ticket is reopen, and the comment path must work afterwards.
        var ticket = await context.Tickets.SingleAsync(t => t.Id == seeded.ClosedTicketId);
        ticket.Reopen(seeded.AgentId);
        await context.SaveChangesAsync();

        var result = await handler.Handle(
            new CreateTicketCommentCommand(seeded.ClosedTicketId, "Back again", IsInternal: false),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    private static ICurrentUserService CreateCurrentUser(int userId, UserRole role)
    {
        var currentUser = new Mock<ICurrentUserService>();

        currentUser.Setup(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.Role).Returns(role.ToString());

        return currentUser.Object;
    }

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }

    private static async Task<Seeded> SeedAsync(TestApplicationDbContext context)
    {
        var agent = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);
        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");

        context.Users.AddRange(agent, customer);
        await context.SaveChangesAsync();

        var ticket = Ticket.Create("Old ticket", "Already finished", categoryId: 1, TicketPriority.Low, customer.Id);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var comment = ticket.AddComment("The original comment", customer.Id, isInternal: false);

        // A ticket only reaches Closed through the full path, and only an assignee may walk it.
        ticket.Assign(agent.Id, actionByUserId: null);
        ticket.StartProgress(agent.Id);
        ticket.Resolve(agent.Id);
        ticket.Close(agent.Id);

        await context.SaveChangesAsync();

        return new Seeded(agent.Id, ticket.Id, comment.Id);
    }

    private sealed record Seeded(int AgentId, int ClosedTicketId, int CommentId);
}
