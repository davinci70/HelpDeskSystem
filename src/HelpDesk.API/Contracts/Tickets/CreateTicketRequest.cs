namespace HelpDesk.API.Contracts.Tickets;

/// <summary>
/// The body of <c>POST /api/Tickets</c>.
/// </summary>
/// <param name="Title">A short subject for the ticket, at most 200 characters.</param>
/// <param name="Description">What went wrong, at most 2000 characters.</param>
/// <param name="CategoryId">The id of the category the ticket belongs to.</param>
/// <param name="Priority">How urgent it is: 1 Low, 2 Medium, 3 High, 4 Critical.</param>
public sealed record CreateTicketRequest(
    string Title,
    string Description,
    int CategoryId,
    TicketPriority Priority 
);
