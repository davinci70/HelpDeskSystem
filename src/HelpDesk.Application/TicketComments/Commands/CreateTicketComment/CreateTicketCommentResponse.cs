namespace HelpDesk.Application.TicketComments.Commands.CreateTicketComment;

/// <summary>
/// The comment that was added.
/// </summary>
/// <param name="Id">The id of the comment.</param>
/// <param name="TicketId">The ticket it belongs to.</param>
/// <param name="CreatedByUserId">The user who wrote it.</param>
/// <param name="Content">The text of the comment.</param>
/// <param name="IsInternal">True when only agents and admins can read it.</param>
/// <param name="CreatedAtUtc">When it was written, in UTC.</param>
/// <param name="UpdatedAtUtc">When it was last edited, in UTC. Null while it has never been edited.</param>
public sealed record CreateTicketCommentResponse(
        int Id,
        int TicketId,
        int CreatedByUserId,
        string Content,
        bool IsInternal,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc
);
