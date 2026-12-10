using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.Tickets.Commands.AssignTicket;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.Tickets.Commands.AssignTicket;

public sealed class AssignTicketCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenTicketDoesNotExist()
    {
        // Arrange
        await using var context = CreateContext();

        var handler = CreateHandler(context, userId: 1, role: UserRole.Admin);

        // Act
        var result = await handler.Handle(
            new AssignTicketCommand(TicketId: 999, UserId: 2),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);
    }

    [Fact]
    public async Task Handle_ShouldReturnTicketNotFound_WhenAgentAsksToAssignATicketAssignedToAnotherAgent()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        ticket.Assign(users.AgentId, actionByUserId: users.AdminId);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.SecondAgentId, UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new AssignTicketCommand(ticket.Id, users.SecondAgentId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketNotFound);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.AssigneeId.Should().Be(users.AgentId);
    }

    [Fact]
    public async Task Handle_ShouldReturnAgentNotFound_WhenTheAssigneeDoesNotExist()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.AdminId, UserRole.Admin);

        // Act
        var result = await handler.Handle(
            new AssignTicketCommand(ticket.Id, 999),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AgentErrors.AgentNotFound);
    }

    [Fact]
    public async Task Handle_ShouldReturnUserIsNotAnAgent_WhenTheAssigneeIsACustomer()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.AdminId, UserRole.Admin);

        // Act
        var result = await handler.Handle(
            new AssignTicketCommand(ticket.Id, users.CustomerId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.UserIsNotAnAgent);
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotAssignToOthers_WhenAnAgentAssignsToAnotherAgent()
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
            new AssignTicketCommand(ticket.Id, users.SecondAgentId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.CannotAssignToOthers);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.AssigneeId.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotAssignToOthers_WhenACustomerAssignsATicket()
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
            new AssignTicketCommand(ticket.Id, users.AgentId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.CannotAssignToOthers);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.AssigneeId.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ShouldReturnAlreadyAssigned_WhenAnAgentClaimsATicketAssignedToThemselves()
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
            new AssignTicketCommand(ticket.Id, users.AgentId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.TicketAlreadyAssigned);
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotAssignClosed_WhenAnAgentClaimsAClosedTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        ticket.Assign(users.AgentId, actionByUserId: users.AdminId);
        ticket.StartProgress(actionByUserId: users.AgentId);
        ticket.Resolve(actionByUserId: users.AgentId);
        ticket.Close(actionByUserId: users.AgentId);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.AgentId, UserRole.Agent);

        // Act
        var result = await handler.Handle(
            new AssignTicketCommand(ticket.Id, users.AgentId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.CannotAssignClosed);
    }

    [Fact]
    public async Task Handle_ShouldReturnCannotAssignClosed_WhenAnAdminAssignsAClosedTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        ticket.Assign(users.AgentId, actionByUserId: users.AdminId);
        ticket.StartProgress(actionByUserId: users.AgentId);
        ticket.Resolve(actionByUserId: users.AgentId);
        ticket.Close(actionByUserId: users.AgentId);

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.AdminId, UserRole.Admin);

        // Act
        var result = await handler.Handle(
            new AssignTicketCommand(ticket.Id, users.SecondAgentId),
            CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketErrors.CannotAssignClosed);

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.AssigneeId.Should().Be(users.AgentId);
    }

    [Fact]
    public async Task Handle_ShouldAssignTheTicket_WhenAnAgentClaimsAnUnassignedTicketForThemselves()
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
            new AssignTicketCommand(ticket.Id, users.AgentId),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.AssigneeId.Should().Be(users.AgentId);
    }

    [Fact]
    public async Task Handle_ShouldReassignTheTicket_WhenAnAdminAssignsAnAssignedTicketToAnotherAgent()
    {
        // Arrange
        await using var context = CreateContext();
        var users = await SeedUsers(context);

        var ticket = CreateTicket(users.CustomerId);
        ticket.Assign(users.AgentId, actionByUserId: users.AdminId);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, users.AdminId, UserRole.Admin);

        // Act
        var result = await handler.Handle(
            new AssignTicketCommand(ticket.Id, users.SecondAgentId),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var stored = await context.Tickets.SingleAsync(t => t.Id == ticket.Id);
        stored.AssigneeId.Should().Be(users.SecondAgentId);
    }

    private static AssignTicketCommandHandler CreateHandler(
        TestApplicationDbContext context,
        int userId,
        UserRole role)
    {
        var currentUser = new Mock<ICurrentUserService>();

        currentUser.Setup(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.Role).Returns(role.ToString());

        return new AssignTicketCommandHandler(context, currentUser.Object);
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
