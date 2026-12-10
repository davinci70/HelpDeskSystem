namespace HelpDesk.Application.Errors;

public static class TicketCommentErrors
{
    public static readonly Error InternalCommentNotAllowed =
        new ("TicketComments.InternalCommentNotAllowed", "Internal comments are not allowed for this user.", StatusCodes.Status403Forbidden);

    public static readonly Error CommentNotFound =
        new ("TicketComments.NotFound", "The ticket comment was not found", StatusCodes.Status404NotFound);
    
    public static readonly Error CommentAccessDenied =
        new ("TicketComments.AccessDenied", "Access to the ticket comment is denied", StatusCodes.Status403Forbidden);

    public static readonly Error PublicCommentNotAllowed =
        new("TicketComments.PublicCommentNotAllowed", "Public comments are not allowed for this user.", StatusCodes.Status403Forbidden);

    // A closed ticket is read-only, so these are expected answers. The handlers return them as
    // typed failures rather than letting the aggregate throw and reach the global handler.
    public static readonly Error CannotCommentOnClosedTicket =
        new("TicketComments.CannotCommentOnClosedTicket", "A closed ticket cannot be commented on. Reopen it first.", StatusCodes.Status409Conflict);

    public static readonly Error CannotEditCommentOnClosedTicket =
        new("TicketComments.CannotEditCommentOnClosedTicket", "A comment on a closed ticket cannot be edited. Reopen it first.", StatusCodes.Status409Conflict);

    public static readonly Error CannotDeleteCommentOnClosedTicket =
        new("TicketComments.CannotDeleteCommentOnClosedTicket", "A comment on a closed ticket cannot be deleted. Reopen it first.", StatusCodes.Status409Conflict);
}
