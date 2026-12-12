namespace HelpDesk.Application.Tickets.Queries.GetTicketById;

/// <summary>
/// One ticket in full.
/// </summary>
/// <param name="Id">The id of the ticket.</param>
/// <param name="Title">The subject the ticket was opened with.</param>
/// <param name="Description">What the customer reported.</param>
/// <param name="Priority">1 Low, 2 Medium, 3 High, 4 Critical.</param>
/// <param name="Status">1 Open, 2 InProgress, 3 Resolved, 4 Closed.</param>
/// <param name="CreatedAtUtc">When the ticket was opened, in UTC.</param>
/// <param name="Category">The category the ticket is filed under.</param>
/// <param name="AssigneeId">The agent who owns the ticket, or null while it is unassigned.</param>
/// <param name="AssigneeName">That agent's name, or null while it is unassigned.</param>
public record GetTicketByIdResponse(
    int Id,
    string Title,
    string Description,
    TicketPriority Priority,
    TicketStatus Status,
    DateTime CreatedAtUtc,
    CategoryResponse Category,
    int? AssigneeId,
    string? AssigneeName
);
