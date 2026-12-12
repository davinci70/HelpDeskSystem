namespace HelpDesk.API.Contracts.TicketComments;

/// <summary>
/// The body of <c>PATCH /api/Tickets/{ticketId}/comments/{commentId}</c>.
/// </summary>
/// <param name="Content">The new text of the comment, at most 2000 characters.</param>
public record UpdateTicketCommentRequest(
    string Content
);