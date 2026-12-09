namespace HelpDesk.Application.Tickets.Queries.GetTicketHistory;

public sealed record GetTicketHistoryResponse(
    int Id,
    int TicketId,
    string Type,
    string Description,
    int? ActionByUserId,
    string? ActionByUserFullName,
    int? TicketCommentId,
    DateTime CreatedAtUtc);
