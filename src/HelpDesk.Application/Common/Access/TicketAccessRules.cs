namespace HelpDesk.Application.Common.Access;

/// <summary>
/// The one place that decides who may see or change a ticket: a customer the tickets they created,
/// an agent the unassigned ones plus the ones assigned to them, an admin everything. Reading and
/// writing are separate rules, because an agent may look at the queue but may only work on a ticket
/// once it is theirs. Every ticket handler uses this, so the rule cannot drift between the read,
/// comment, history, workflow and update paths.
/// </summary>
public static class TicketAccessRules
{
    /// <summary>Narrows a ticket query to the rows the caller is allowed to see.</summary>
    public static IQueryable<Ticket> VisibleTo(this IQueryable<Ticket> tickets, ICurrentUserService currentUser)
    {
        if (currentUser.IsInRole(UserRole.Customer))
            return tickets.Where(t => t.CreatedByUserId == currentUser.UserId);

        if (currentUser.IsInRole(UserRole.Agent))
            return tickets.Where(t => t.AssigneeId == currentUser.UserId || t.AssigneeId == null);

        if (currentUser.IsInRole(UserRole.Admin))
            return tickets;

        return tickets.Where(_ => false);
    }

    /// <summary>Tells whether the caller may read a ticket that has already been loaded.</summary>
    public static bool CanAccess(this Ticket ticket, ICurrentUserService currentUser)
    {
        if (currentUser.IsInRole(UserRole.Admin))
            return true;

        if (currentUser.IsInRole(UserRole.Customer))
            return ticket.CreatedByUserId == currentUser.UserId;

        if (currentUser.IsInRole(UserRole.Agent))
            return ticket.AssigneeId == currentUser.UserId || ticket.AssigneeId is null;

        return false;
    }

    /// <summary>
    /// Tells whether the caller may change a ticket. An agent has to own the ticket to edit it,
    /// transition it or comment on it, so seeing the queue never turns into working on it.
    /// </summary>
    public static bool CanModify(this Ticket ticket, ICurrentUserService currentUser)
    {
        if (currentUser.IsInRole(UserRole.Admin))
            return true;

        if (currentUser.IsInRole(UserRole.Customer))
            return ticket.CreatedByUserId == currentUser.UserId;

        if (currentUser.IsInRole(UserRole.Agent))
            return ticket.AssigneeId == currentUser.UserId;

        return false;
    }

    /// <summary>
    /// Tells whether the caller may take a ticket over. A closed ticket is read-only for everyone,
    /// so nobody assigns it: the way back is to reopen it and assign it afterwards. While a ticket
    /// is open, an agent may take it only while it is unassigned, and an admin may hand it to any
    /// agent. Reopening is deliberately not routed through this method.
    /// </summary>
    public static bool CanClaim(this Ticket ticket, ICurrentUserService currentUser)
    {
        if (ticket.Status == TicketStatus.Closed)
            return false;

        if (currentUser.IsInRole(UserRole.Admin))
            return true;

        if (currentUser.IsInRole(UserRole.Agent))
            return ticket.AssigneeId is null;

        return false;
    }
}
