namespace HelpDesk.Application.Common.Access;

public static class TicketCommentAccessRules
{
    public static IQueryable<TicketComment> ApplyCommentVisibility(this IQueryable<TicketComment> query, ICurrentUserService currentUser)
    {
        if (currentUser.Role == nameof(UserRole.Customer))
            query = query.Where(t => !t.IsInternal);

        return query;
    }
}
