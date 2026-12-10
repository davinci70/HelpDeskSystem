namespace HelpDesk.Application.Common.Access;

/// <summary>
/// The one place that decides who may see or change a ticket: a customer the tickets they created,
/// an agent the ones assigned to them, an admin everything. Every ticket handler uses this, so the
/// rule cannot drift between the read, comment, history and update paths.
/// </summary>
public static class TicketAccessRules
{
    /// <summary>Narrows a ticket query to the rows the caller is allowed to see.</summary>
    public static IQueryable<Ticket> VisibleTo(this IQueryable<Ticket> tickets, ICurrentUserService currentUser)
    {
        if (currentUser.IsInRole(UserRole.Customer))
            return tickets.Where(t => t.CreatedByUserId == currentUser.UserId);

        if (currentUser.IsInRole(UserRole.Agent))
            return tickets.Where(t => t.AssigneeId == currentUser.UserId);

        if (currentUser.IsInRole(UserRole.Admin))
            return tickets;

        return tickets.Where(_ => false);
    }

    /// <summary>Tells whether the caller may see or change a ticket that has already been loaded.</summary>
    public static bool CanAccess(this Ticket ticket, ICurrentUserService currentUser)
    {
        if (currentUser.IsInRole(UserRole.Admin))
            return true;

        if (currentUser.IsInRole(UserRole.Customer))
            return ticket.CreatedByUserId == currentUser.UserId;

        if (currentUser.IsInRole(UserRole.Agent))
            return ticket.AssigneeId == currentUser.UserId;

        return false;
    }
}
