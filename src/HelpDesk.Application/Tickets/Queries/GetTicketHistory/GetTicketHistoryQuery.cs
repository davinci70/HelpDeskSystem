namespace HelpDesk.Application.Tickets.Queries.GetTicketHistory;

public sealed record GetTicketHistoryQuery(int TicketId)
    : IQuery<IReadOnlyList<GetTicketHistoryResponse>>;
