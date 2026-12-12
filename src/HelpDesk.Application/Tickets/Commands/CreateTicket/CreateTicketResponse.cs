namespace HelpDesk.Application.Tickets.Commands.CreateTicket;

/// <summary>
/// The ticket that was opened.
/// </summary>
/// <param name="Id">The id of the new ticket. GET /api/Tickets/{id} returns it in full.</param>
/// <param name="Title">The subject it was opened with.</param>
/// <param name="Status">Always Open, 1.</param>
/// <param name="CreatedAtUtc">When it was opened, in UTC.</param>
public sealed record CreateTicketResponse(
    int Id,
    string Title,
    TicketStatus Status,
    DateTime CreatedAtUtc
);
