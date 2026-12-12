namespace HelpDesk.API.Contracts.Tickets;

/// <summary>
/// The body of <c>POST /api/Tickets/{id}/assign</c>.
/// </summary>
/// <param name="UserId">The id of the agent who should own the ticket. An agent may only name themselves; an admin may name any agent.</param>
public record AssignTicketRequest(
    int UserId    
);
