namespace HelpDesk.API.Contracts.Tickets;

/// <summary>
/// The body of <c>PUT /api/Tickets/{id}</c>.
/// </summary>
/// <param name="Title">The subject of the ticket, at most 200 characters.</param>
/// <param name="Description">The full description, at most 4000 characters.</param>
/// <param name="Priority">How urgent it is: 1 Low, 2 Medium, 3 High, 4 Critical.</param>
/// <param name="CategoryId">The id of the category the ticket now belongs to.</param>
public record UpdateTicketRequest(
    string Title,
    string Description,
    TicketPriority Priority,
    int CategoryId
);