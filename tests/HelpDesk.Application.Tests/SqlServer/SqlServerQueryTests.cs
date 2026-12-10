using FluentAssertions;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Common.Models;
using HelpDesk.Application.Tickets.Queries.GetTicketById;
using HelpDesk.Application.Tickets.Queries.GetTicketHistory;
using HelpDesk.Application.Tickets.Queries.GetTickets;
using HelpDesk.Domain.Entities;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Users;
using HelpDesk.Domain.Enums;
using HelpDesk.Infrastructure.Persistence.DbContext;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.SqlServer;

/// <summary>
/// The paths the in-memory provider cannot prove: LIKE translation and collation, a paged count, a
/// correlated subquery in the history projection, and ORDER BY on the server.
/// </summary>
public sealed class SqlServerQueryTests(SqlServerDatabase database) : IClassFixture<SqlServerDatabase>
{
    [SqlServerFact]
    public async Task Search_ShouldMatchTitleAndDescription_IgnoringCase()
    {
        await database.UsingDatabaseAsync(async context =>
        {
            var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");
            var category = Category.Create("Hardware");

            context.Users.Add(customer);
            context.Categories.Add(category);
            await context.SaveChangesAsync();

            context.Tickets.AddRange(
                Ticket.Create("Printer is offline", "Third floor", category.Id, TicketPriority.Medium, customer.Id),
                Ticket.Create("Queue is stuck", "The printer queue never drains", category.Id, TicketPriority.Low, customer.Id),
                Ticket.Create("VPN drops", "Every few minutes", category.Id, TicketPriority.High, customer.Id));

            await context.SaveChangesAsync();

            var handler = new GetTicketsQueryHandler(context, CreateCurrentUser(UserRole.Admin));

            var lower = await handler.Handle(new GetTicketsQuery(Search: "printer"), CancellationToken.None);
            var upper = await handler.Handle(new GetTicketsQuery(Search: "PRINTER"), CancellationToken.None);
            var missing = await handler.Handle(new GetTicketsQuery(Search: "toaster"), CancellationToken.None);

            lower.Value.TotalCount.Should().Be(2);
            upper.Value.TotalCount.Should().Be(2);
            missing.Value.TotalCount.Should().Be(0);
        });
    }

    [SqlServerFact]
    public async Task Listing_ShouldReportTheTotalCount_AndReturnOnlyTheRequestedPage()
    {
        await database.UsingDatabaseAsync(async context =>
        {
            var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");
            var category = Category.Create("Hardware");

            context.Users.Add(customer);
            context.Categories.Add(category);
            await context.SaveChangesAsync();

            for (var index = 1; index <= 12; index++)
            {
                context.Tickets.Add(Ticket.Create(
                    $"Ticket {index:00}",
                    "Body",
                    category.Id,
                    TicketPriority.Medium,
                    customer.Id));
            }

            await context.SaveChangesAsync();

            var handler = new GetTicketsQueryHandler(context, CreateCurrentUser(UserRole.Admin));

            var result = await handler.Handle(
                new GetTicketsQuery(Page: 2, PageSize: 5, SortBy: TicketSortField.Title),
                CancellationToken.None);

            result.Value.TotalCount.Should().Be(12);
            result.Value.Page.Should().Be(2);
            result.Value.PageSize.Should().Be(5);
            result.Value.Items.Should().HaveCount(5);
            result.Value.Items.Select(t => t.Title).Should().ContainInOrder(
                "Ticket 06", "Ticket 07", "Ticket 08", "Ticket 09", "Ticket 10");
        });
    }

    [SqlServerFact]
    public async Task Listing_ShouldSortByPriority_OnTheServer()
    {
        await database.UsingDatabaseAsync(async context =>
        {
            var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");
            var category = Category.Create("Hardware");

            context.Users.Add(customer);
            context.Categories.Add(category);
            await context.SaveChangesAsync();

            context.Tickets.AddRange(
                Ticket.Create("Low one", "Body", category.Id, TicketPriority.Low, customer.Id),
                Ticket.Create("Critical one", "Body", category.Id, TicketPriority.Critical, customer.Id),
                Ticket.Create("High one", "Body", category.Id, TicketPriority.High, customer.Id));

            await context.SaveChangesAsync();

            var handler = new GetTicketsQueryHandler(context, CreateCurrentUser(UserRole.Admin));

            var result = await handler.Handle(
                new GetTicketsQuery(SortBy: TicketSortField.Priority, Descending: true),
                CancellationToken.None);

            result.Value.Items.Select(t => t.Priority).Should().ContainInOrder(
                TicketPriority.Critical, TicketPriority.High, TicketPriority.Low);
        });
    }

    [SqlServerFact]
    public async Task History_ShouldComeBackInOrder_WithTheActorNameResolved()
    {
        await database.UsingDatabaseAsync(async context =>
        {
            var admin = User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin);
            var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");

            context.Users.AddRange(admin, customer);
            await context.SaveChangesAsync();

            var category = Category.Create("Hardware");
            context.Categories.Add(category);
            await context.SaveChangesAsync();

            var ticket = Ticket.Create("Printer is offline", "Third floor", category.Id, TicketPriority.Medium, customer.Id);
            context.Tickets.Add(ticket);
            await context.SaveChangesAsync();

            context.TicketHistories.AddRange(
                TicketHistory.Created(ticket.Id, customer.Id),
                TicketHistory.Assigned(ticket.Id, "Dana Admin", admin.Id),
                TicketHistory.DetailsUpdated(ticket.Id, actionByUserId: null));

            await context.SaveChangesAsync();

            var handler = new GetTicketHistoryHandler(context, CreateCurrentUser(UserRole.Admin));

            var result = await handler.Handle(new GetTicketHistoryQuery(ticket.Id), CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            result.Value.Should().HaveCount(3);
            result.Value.Select(row => row.Type).Should().ContainInOrder(
                nameof(TicketHistoryType.Created),
                nameof(TicketHistoryType.Assigned),
                nameof(TicketHistoryType.DetailsUpdated));

            result.Value[0].ActionByUserFullName.Should().Be("Sara Customer");
            result.Value[1].ActionByUserFullName.Should().Be("Dana Admin");
            result.Value[2].ActionByUserFullName.Should().BeNull();
        });
    }

    [SqlServerFact]
    public async Task Detail_ShouldIncludeTheAssigneeName()
    {
        await database.UsingDatabaseAsync(async context =>
        {
            var agent = User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent);
            var customer = User.Create("Sara Customer", "sara@test.com", "hashed-password");

            context.Users.AddRange(agent, customer);
            await context.SaveChangesAsync();

            var category = Category.Create("Hardware");
            context.Categories.Add(category);
            await context.SaveChangesAsync();

            var ticket = Ticket.Create("Printer is offline", "Third floor", category.Id, TicketPriority.Medium, customer.Id);
            ticket.Assign(agent.Id, actionByUserId: null);

            context.Tickets.Add(ticket);
            await context.SaveChangesAsync();

            var handler = new GetTicketByIdHandler(context, CreateCurrentUser(UserRole.Admin, customer.Id));

            var result = await handler.Handle(new GetTicketByIdQuery(ticket.Id), CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            result.Value.AssigneeId.Should().Be(agent.Id);
            result.Value.AssigneeName.Should().Be("Omar Agent");
        });
    }

    private static ICurrentUserService CreateCurrentUser(UserRole role, int? userId = null)
    {
        var currentUser = new Mock<ICurrentUserService>();

        currentUser.Setup(x => x.UserId).Returns(userId ?? 1);
        currentUser.Setup(x => x.Role).Returns(role.ToString());

        return currentUser.Object;
    }
}
