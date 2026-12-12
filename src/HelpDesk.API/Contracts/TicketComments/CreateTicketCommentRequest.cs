namespace HelpDesk.API.Contracts.TicketComments;

/// <summary>
/// The body of <c>POST /api/Tickets/{id}/comments</c>.
/// </summary>
/// <param name="Content">The text of the comment, at most 2000 characters.</param>
/// <param name="IsInternal">True for a note only agents and admins see. A customer asking for one is refused with 403.</param>
public record CreateTicketCommentRequest(
    string Content,
    bool IsInternal
);
