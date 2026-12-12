namespace HelpDesk.Application.Tickets.Queries.GetTickets;

/// <summary>One row of the ticket list.</summary>
/// <param name="Id">The ticket id.</param>
/// <param name="Title">The subject the ticket was opened with.</param>
/// <param name="Priority">1 Low, 2 Medium, 3 High, 4 Critical.</param>
/// <param name="Status">1 Open, 2 InProgress, 3 Resolved, 4 Closed.</param>
/// <param name="CreatedAtUtc">When the ticket was opened, in UTC.</param>
/// <param name="CategoryName">The category the ticket was filed under.</param>
public record GetTicketSummaryResponse(
    int Id,
    string Title,
    TicketPriority Priority,
    TicketStatus Status,
    DateTime CreatedAtUtc,
    string CategoryName
);
