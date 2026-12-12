namespace HelpDesk.Application.Tickets.Queries.GetTicketById;

/// <summary>
/// The category a ticket is filed under.
/// </summary>
/// <param name="Id">The id of the category.</param>
/// <param name="Name">Its name.</param>
public record CategoryResponse(
     int Id,
    string Name
);
