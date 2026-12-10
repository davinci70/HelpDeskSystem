using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.TicketComments.Commands.CreateTicketComment;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.TicketComments.Commands.CreateTicketComment;

public sealed class CreateTicketCommentCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenTicketDoesNotExist()
    {
        // Arrange
        await using var context = CreateContext();

        var handler = CreateHandler(context, userId: 2, role: UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new CreateTicketCommentCommand(TicketId: 999, Content: "Hello", IsInternal: false),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);
    }

    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenAnAgentCommentsOnAnUnassignedTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.AgentId, UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new CreateTicketCommentCommand(ticket.Id, "I will take a look", IsInternal: true),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);

        context.TicketComments.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_ShouldAddTheComment_WhenTheAgentIsTheAssignee()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        ticket.Assign(users.AgentId, actionByUserId: users.AdminId);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.AgentId, UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new CreateTicketCommentCommand(ticket.Id, "Looking into this now", IsInternal: true),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Content.Should().Be("Looking into this now");
        result.Value.IsInternal.Should().BeTrue();

        var stored = await context.TicketComments.SingleAsync();
        stored.TicketId.Should().Be(ticket.Id);
        stored.CreatedByUserId.Should().Be(users.AgentId);
    }

    [Fact]
    public async Task Handle_ShouldAddTheComment_WhenTheCustomerOwnsTheTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.CustomerId, UserRole.Customer);

        // Act
        var result = await handler.Handle(
            new CreateTicketCommentCommand(ticket.Id, "Any update?", IsInternal: false),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.TicketComments.SingleAsync();
        stored.CreatedByUserId.Should().Be(users.CustomerId);
        stored.IsInternal.Should().BeFalse();
    }

    private static CreateTicketCommentCommandHandler CreateHandler(
        TestApplicationDbContext context,
        int userId,
        UserRole role)
    {
        var currentUser = new Mock<ICurrentUserService>();

        currentUser.Setup(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.Role).Returns(role.ToString());

        return new CreateTicketCommentCommandHandler(context, currentUser.Object);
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
        var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");

        context.Users.AddRange(admin, agent, customer);
        await context.SaveChangesAsync();

        return new SeededUsers(admin.Id, agent.Id, customer.Id);
    }

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }

    private sealed record SeededUsers(int AdminId, int AgentId, int CustomerId);
}
