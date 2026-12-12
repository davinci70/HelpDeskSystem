namespace HelpDesk.Application.Tickets.Queries.GetTicketHistory;

/// <summary>
/// One recorded step of a ticket.
/// </summary>
/// <param name="Id">The id of the history row.</param>
/// <param name="TicketId">The ticket it belongs to.</param>
/// <param name="Type">What happened: Created, Assigned, Started, Resolved, Closed, Reopened, CommentAdded and the edit events.</param>
/// <param name="Description">A sentence describing the step, as it was written when it happened.</param>
/// <param name="ActionByUserId">The user who took the step, when it was taken by a user.</param>
/// <param name="ActionByUserFullName">That user's name, so a client does not have to look it up.</param>
/// <param name="TicketCommentId">The comment the step is about, when the step is a comment event.</param>
/// <param name="CreatedAtUtc">When the step happened, in UTC.</param>
public sealed record GetTicketHistoryResponse(
    int Id,
    int TicketId,
    string Type,
    string Description,
    int? ActionByUserId,
    string? ActionByUserFullName,
    int? TicketCommentId,
    DateTime CreatedAtUtc);
