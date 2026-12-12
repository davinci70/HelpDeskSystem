namespace HelpDesk.Application.Tickets.Queries.GetTickets;

/// <summary>
/// The filters, the sort and the page that <c>GET /api/Tickets</c> takes.
/// </summary>
/// <param name="Page">The page to return, starting at 1.</param>
/// <param name="PageSize">How many tickets one page holds.</param>
/// <param name="Status">Keep only tickets in this status: 1 Open, 2 InProgress, 3 Resolved, 4 Closed.</param>
/// <param name="Priority">Keep only tickets with this priority: 1 Low, 2 Medium, 3 High, 4 Critical.</param>
/// <param name="CategoryId">Keep only tickets filed under this category.</param>
/// <param name="Search">Keep only tickets whose title or description contains this text, ignoring case.</param>
/// <param name="SortBy">CreatedAt, Title, Priority or Status.</param>
/// <param name="Descending">True to reverse the order.</param>
public record GetTicketsQuery(
     int Page = 1,
    int PageSize = 10,
    TicketStatus? Status = null,
    TicketPriority? Priority = null,
    int? CategoryId = null,
    string? Search = null,
    TicketSortField SortBy = TicketSortField.CreatedAt,
    bool Descending = false
) : IQuery<PagedResult<GetTicketSummaryResponse>>;
