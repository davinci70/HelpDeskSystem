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
        var secondAgent = User.Create("Mona Agent", "agent2@helpdesk.demo", passwordHasher.Hash(DemoPassword), UserRole.Agent);
        var sara = User.Create("Sara Customer", "customer@helpdesk.demo", passwordHasher.Hash(DemoPassword), UserRole.Customer);
        var youssef = User.Create("Youssef Customer", "customer2@helpdesk.demo", passwordHasher.Hash(DemoPassword), UserRole.Customer);

        var hardware = Category.Create("Hardware");
        var billing = Category.Create("Billing");
        var accounts = Category.Create("Access and accounts");

        db.Users.AddRange(admin, agent, secondAgent, sara, youssef);
        db.Categories.AddRange(hardware, billing, accounts);

        await db.SaveChangesAsync(cancellationToken);

        // Two customers and two agents, so the visibility rule shows up in the demo: each customer
        // owns three tickets, each agent sees the two waiting in the queue plus the two assigned to
        // them, the tickets of the second agent are invisible to the first agent but visible to the
        // admin, and the admin sees all six.
        var laptop = Ticket.Create(
            "Laptop will not boot after the latest update",
            "After installing the update the screen stays black. The power light is on and the fan spins up.",
            hardware.Id,
            TicketPriority.High,
            sara.Id);

        var invoice = Ticket.Create(
            "Duplicate invoice for October",
            "I was charged twice for the October plan. Both charges are on the same card, one day apart.",
            billing.Id,
            TicketPriority.Medium,
            sara.Id);

        var vpn = Ticket.Create(
            "VPN drops every few minutes",
            "The connection drops roughly every five minutes and reconnects on its own. It started on Monday.",
            accounts.Id,
            TicketPriority.Low,
            youssef.Id);

        var printer = Ticket.Create(
            "Printer on the third floor is offline",
            "The printer shows as offline for everyone on the third floor since this morning.",
            hardware.Id,
            TicketPriority.Medium,
            youssef.Id);

        var outlook = Ticket.Create(
            "Outlook keeps asking for the password",
            "Outlook asks for the password every morning and never keeps it, so the mailbox is unusable until I retype it.",
            accounts.Id,
            TicketPriority.Medium,
            youssef.Id);

        // The third ticket of the first customer, so both customers own three.
        var resetLink = Ticket.Create(
            "Password reset link never arrives",
            "I ask for a password reset and the email never turns up. I checked the spam folder and tried three times.",
            accounts.Id,
            TicketPriority.High,
            sara.Id);

        db.Tickets.AddRange(laptop, invoice, vpn, printer, outlook, resetLink);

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

        // Owned by the second agent, so the first agent never sees it and the admin still does.
        outlook.Assign(secondAgent.Id, admin.Id);

        resetLink.Assign(secondAgent.Id, admin.Id);
        resetLink.StartProgress(secondAgent.Id);
        resetLink.AddComment(
            "Reset links are being delivered again. I asked the mail team to check the relay as well.",
            secondAgent.Id,
            isInternal: true);

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Demo data seeded: 5 users, 3 categories and 6 tickets. Sign in with admin@helpdesk.demo, agent@helpdesk.demo, agent2@helpdesk.demo, customer@helpdesk.demo or customer2@helpdesk.demo.");
    }
}
