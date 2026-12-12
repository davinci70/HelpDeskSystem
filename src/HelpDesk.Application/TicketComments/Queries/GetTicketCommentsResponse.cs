namespace HelpDesk.Application.TicketComments.Queries;

/// <summary>
/// One comment on a ticket.
/// </summary>
/// <param name="Id">The id of the comment.</param>
/// <param name="TicketId">The ticket it belongs to.</param>
/// <param name="CreatedByUserId">The user who wrote it.</param>
/// <param name="CreatedByUserFullName">The name of that user, so a client does not have to look it up.</param>
/// <param name="Content">The text of the comment.</param>
/// <param name="IsInternal">True when only agents and admins can read it. A customer never receives those.</param>
/// <param name="CreatedAtUtc">When it was written, in UTC.</param>
/// <param name="UpdatedAtUtc">When it was last edited, in UTC. Null while it has never been edited.</param>
public sealed record GetTicketCommentsResponse(
    int Id,
    int TicketId,
    int CreatedByUserId,
    string CreatedByUserFullName,
    string Content,
    bool IsInternal,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc
);
