namespace HelpDesk.Application.TicketComments.Commands.DeleteTicketComment;

public class DeleteTicketCommentCommandHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<DeleteTicketCommentCommand, Result>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<Result> Handle(DeleteTicketCommentCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _context.Tickets
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken);

        // A ticket the caller may not change is reported as missing, so the API never confirms that
        // someone else's ticket exists.
        if (ticket is null || !ticket.CanModify(_currentUser))
            return Result.Failure(TicketErrors.TicketNotFound);

        if (ticket.Status == TicketStatus.Closed)
            return Result.Failure(TicketCommentErrors.CannotDeleteCommentOnClosedTicket);

        var comment = await _context.TicketComments
            .Include(c => c.Ticket)
            .FirstOrDefaultAsync(c => c.Id == request.CommentId && c.TicketId == request.TicketId, cancellationToken);

        if (comment is null)
            return Result.Failure(TicketCommentErrors.CommentNotFound);

        if (!UserCanDeleteComment(comment))
            return Result.Failure(TicketCommentErrors.CommentAccessDenied);

        comment.Ticket.DeleteComment(comment, _currentUser.UserId!.Value);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private bool UserCanDeleteComment(TicketComment comment)
    {
        // The ticket check above already proved the caller owns this ticket (an agent only reaches
        // it as its assignee), so the only question left is whether the comment is theirs.
        if (_currentUser.IsInRole(UserRole.Admin))
            return true;

        if (_currentUser.IsInRole(UserRole.Customer) || _currentUser.IsInRole(UserRole.Agent))
            return comment.CreatedByUserId == _currentUser.UserId;

        return false;
    }
}
