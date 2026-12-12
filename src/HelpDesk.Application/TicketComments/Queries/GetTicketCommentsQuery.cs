namespace HelpDesk.Application.TicketComments.Queries;

/// <summary>
/// The page of comments that <c>GET /api/Tickets/{id}/comments</c> takes.
/// </summary>
/// <param name="Page">The page to return, starting at 1.</param>
/// <param name="PageSize">How many comments one page holds.</param>
/// <param name="TicketId">Set from the route, not from the query string.</param>
public sealed record GetTicketCommentsQuery(
    int TicketId,
    int Page = 1,
    int PageSize = 10
) : IQuery<PagedResult<GetTicketCommentsResponse>>;