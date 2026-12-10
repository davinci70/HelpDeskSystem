using FluentAssertions;
using HelpDesk.Application.Common.Access;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.Common.Access;

/// <summary>
/// The access rule is the security boundary of the whole API, so it is tested on its own as well as
/// through the handlers: who may see a ticket and who may change one are two different questions.
/// </summary>
public sealed class TicketAccessRulesTests
{
    [Fact]
    public async Task VisibleTo_ShouldReturnOnlyTheirOwnTickets_ForACustomer()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        // Act
        var visible = await context.Tickets
            .VisibleTo(CreateCurrentUser(seeded.FirstCustomerId, UserRole.Customer))
            .Select(t => t.Id)
            .ToListAsync();

        // Assert
        visible.Should().BeEquivalentTo(new[] { seeded.UnassignedOneId });
    }

    [Fact]
    public async Task VisibleTo_ShouldReturnTheQueueAndTheirOwnTickets_ForAnAgent()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        // Act
        var visible = await context.Tickets
            .VisibleTo(CreateCurrentUser(seeded.AgentId, UserRole.Agent))
            .Select(t => t.Id)
            .ToListAsync();

        // Assert
        visible.Should().BeEquivalentTo(new[]
        {
            seeded.UnassignedOneId,
            seeded.UnassignedTwoId,
            seeded.MineAssignedId,
            seeded.MineClosedId
        });
    }

    [Fact]
    public async Task VisibleTo_ShouldReturnEveryTicket_ForAnAdmin()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        // Act
        var visible = await context.Tickets
            .VisibleTo(CreateCurrentUser(seeded.AdminId, UserRole.Admin))
            .Select(t => t.Id)
            .ToListAsync();

        // Assert
        visible.Should().HaveCount(5);
    }

    [Fact]
    public async Task CanAccess_ShouldBeTrue_ForAnAgentOnAnUnassignedTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var unassigned = await context.Tickets.SingleAsync(t => t.Id == seeded.UnassignedTwoId);

        // Act
        var canAccess = unassigned.CanAccess(CreateCurrentUser(seeded.AgentId, UserRole.Agent));

        // Assert
        canAccess.Should().BeTrue();
    }

    [Fact]
    public async Task CanAccess_ShouldBeFalse_ForAnAgentOnAnotherAgentsTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var otherAgentsTicket = await context.Tickets.SingleAsync(t => t.Id == seeded.OtherAgentsId);

        // Act
        var canAccess = otherAgentsTicket.CanAccess(CreateCurrentUser(seeded.AgentId, UserRole.Agent));

        // Assert
        canAccess.Should().BeFalse();
    }

    [Fact]
    public async Task CanModify_ShouldBeFalse_ForAnAgentOnAnUnassignedTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var unassigned = await context.Tickets.SingleAsync(t => t.Id == seeded.UnassignedTwoId);

        // Act
        var canModify = unassigned.CanModify(CreateCurrentUser(seeded.AgentId, UserRole.Agent));

        // Assert
        canModify.Should().BeFalse();
    }

    [Fact]
    public async Task CanModify_ShouldBeTrue_ForTheAssigneeAndForAnAdmin()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var assignedTicket = await context.Tickets.SingleAsync(t => t.Id == seeded.MineAssignedId);

        // Act
        var assigneeCanModify = assignedTicket.CanModify(CreateCurrentUser(seeded.AgentId, UserRole.Agent));
        var adminCanModify = assignedTicket.CanModify(CreateCurrentUser(seeded.AdminId, UserRole.Admin));

        // Assert
        assigneeCanModify.Should().BeTrue();
        adminCanModify.Should().BeTrue();
    }

    [Fact]
    public async Task CanClaim_ShouldBeTrue_ForAnAgentOnAnUnassignedOpenTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var unassigned = await context.Tickets.SingleAsync(t => t.Id == seeded.UnassignedTwoId);

        // Act
        var canClaim = unassigned.CanClaim(CreateCurrentUser(seeded.AgentId, UserRole.Agent));

        // Assert
        canClaim.Should().BeTrue();
    }

    [Fact]
    public async Task CanClaim_ShouldBeFalse_ForAnAgentOnAnAssignedOrClosedTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var assignedTicket = await context.Tickets.SingleAsync(t => t.Id == seeded.MineAssignedId);
        var closedTicket = await context.Tickets.SingleAsync(t => t.Id == seeded.MineClosedId);

        var agent = CreateCurrentUser(seeded.AgentId, UserRole.Agent);

        // Act
        var canClaimAssigned = assignedTicket.CanClaim(agent);
        var canClaimClosed = closedTicket.CanClaim(agent);

        // Assert
        canClaimAssigned.Should().BeFalse();
        canClaimClosed.Should().BeFalse();
    }

    [Fact]
    public async Task CanClaim_ShouldBeFalse_ForAnAdminOnAClosedTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var closedTicket = await context.Tickets.SingleAsync(t => t.Id == seeded.MineClosedId);

        // Act
        var canClaim = closedTicket.CanClaim(CreateCurrentUser(seeded.AdminId, UserRole.Admin));

        // Assert
        canClaim.Should().BeFalse();
    }

    [Fact]
    public async Task CanClaim_ShouldBeTrue_ForAnAdminOnAnOpenTicket()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var assignedTicket = await context.Tickets.SingleAsync(t => t.Id == seeded.MineAssignedId);

        // Act
        var canClaim = assignedTicket.CanClaim(CreateCurrentUser(seeded.AdminId, UserRole.Admin));

        // Assert
        canClaim.Should().BeTrue();
    }

    [Fact]
    public async Task CanClaim_ShouldBeFalse_ForACustomer()
    {
        // Arrange
        await using var context = CreateContext();
        var seeded = await SeedAsync(context);

        var ownTicket = await context.Tickets.SingleAsync(t => t.Id == seeded.UnassignedOneId);

        // Act
        var canClaim = ownTicket.CanClaim(CreateCurrentUser(seeded.FirstCustomerId, UserRole.Customer));

        // Assert
        canClaim.Should().BeFalse();
    }

    /// <summary>
    /// Five tickets that cover every branch of the rule: two waiting in the queue, one assigned to
    /// the agent, one of the agent's already closed, and one that belongs to a different agent.
    /// </summary>
    private static async Task<SeededTickets> SeedAsync(TestApplicationDbContext context)
    {
        var admin = User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin);
        var agent = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);
        var otherAgent = User.Create("Mona Agent", "mona@test.com", "hashed-password", UserRole.Agent);
        var firstCustomer = User.Create("Sara Customer", "sara@test.com", "hashed-password");
        var secondCustomer = User.Create("Youssef Customer", "youssef@test.com", "hashed-password");

        context.Users.AddRange(admin, agent, otherAgent, firstCustomer, secondCustomer);
        await context.SaveChangesAsync();

        var unassignedOne = Ticket.Create("Own", "Created by the first customer", 1, TicketPriority.Low, firstCustomer.Id);
        var unassignedTwo = Ticket.Create("Queue", "Waiting for an agent", 1, TicketPriority.Medium, secondCustomer.Id);
        var mineAssigned = Ticket.Create("Assigned", "Owned by the agent", 1, TicketPriority.Medium, secondCustomer.Id);
        var mineClosed = Ticket.Create("Closed", "Already finished", 1, TicketPriority.Low, secondCustomer.Id);
        var otherAgents = Ticket.Create("Someone else's", "Owned by another agent", 1, TicketPriority.High, secondCustomer.Id);

        context.Tickets.AddRange(unassignedOne, unassignedTwo, mineAssigned, mineClosed, otherAgents);
        await context.SaveChangesAsync();

        mineAssigned.Assign(agent.Id, admin.Id);
        mineAssigned.StartProgress(agent.Id);

        mineClosed.Assign(agent.Id, admin.Id);
        mineClosed.StartProgress(agent.Id);
        mineClosed.Resolve(agent.Id);
        mineClosed.Close(agent.Id);

        otherAgents.Assign(otherAgent.Id, admin.Id);

        await context.SaveChangesAsync();

        return new SeededTickets(
            admin.Id,
            agent.Id,
            firstCustomer.Id,
            unassignedOne.Id,
            unassignedTwo.Id,
            mineAssigned.Id,
            mineClosed.Id,
            otherAgents.Id);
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

    private sealed record SeededTickets(
        int AdminId,
        int AgentId,
        int FirstCustomerId,
        int UnassignedOneId,
        int UnassignedTwoId,
        int MineAssignedId,
        int MineClosedId,
        int OtherAgentsId);
}
