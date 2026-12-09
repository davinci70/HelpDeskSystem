using HelpDesk.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace HelpDesk.Infrastructure.Persistence;

/// <summary>
/// Fills an empty database with the three roles, a few categories and a handful of tickets so a
/// fresh deployment or a new developer has something to look at. It only runs when
/// <c>Database:SeedDemoData</c> is true and it refuses to touch a database that already has
/// users, so it can never write into a real one.
/// </summary>
public static class DemoDataSeeder
{
    public const string DemoPassword = "Passw0rd!";

    public static async Task SeedAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Demo seed skipped: the database already contains users.");
            return;
        }

        var admin = User.Create("Dana Admin", "admin@helpdesk.demo", passwordHasher.Hash(DemoPassword), UserRole.Admin);
        var agent = User.Create("Omar Agent", "agent@helpdesk.demo", passwordHasher.Hash(DemoPassword), UserRole.Agent);
        var customer = User.Create("Sara Customer", "customer@helpdesk.demo", passwordHasher.Hash(DemoPassword), UserRole.Customer);

        var hardware = Category.Create("Hardware");
        var billing = Category.Create("Billing");
        var accounts = Category.Create("Access and accounts");

        db.Users.AddRange(admin, agent, customer);
        db.Categories.AddRange(hardware, billing, accounts);

        await db.SaveChangesAsync(cancellationToken);

        var laptop = Ticket.Create(
            "Laptop will not boot after the latest update",
            "After installing the update the screen stays black. The power light is on and the fan spins up.",
            hardware.Id,
            TicketPriority.High,
            customer.Id);

        var invoice = Ticket.Create(
            "Duplicate invoice for October",
            "I was charged twice for the October plan. Both charges are on the same card, one day apart.",
            billing.Id,
            TicketPriority.Medium,
            customer.Id);

        var vpn = Ticket.Create(
            "VPN drops every few minutes",
            "The connection drops roughly every five minutes and reconnects on its own. It started on Monday.",
            accounts.Id,
            TicketPriority.Low,
            customer.Id);

        db.Tickets.AddRange(laptop, invoice, vpn);

        await db.SaveChangesAsync(cancellationToken);

        // Domain events carry the ticket id, so the tickets are saved before they are worked on.
        laptop.Assign(agent.Id, admin.Id);
        laptop.StartProgress(agent.Id);
        laptop.AddComment(
            "Thanks for the details. Could you confirm whether the charger light stays on while it is plugged in?",
            agent.Id,
            isInternal: false);

        vpn.Assign(agent.Id, admin.Id);
        vpn.StartProgress(agent.Id);
        vpn.Resolve(agent.Id);

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Demo data seeded: 3 users, 3 categories and 3 tickets. Sign in with admin@helpdesk.demo, agent@helpdesk.demo or customer@helpdesk.demo.");
    }
}
