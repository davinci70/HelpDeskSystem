namespace HelpDesk.Application.TicketComments.Commands.UpdateTicketComment;

public sealed class UpdateTicketCommentCommandHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<UpdateTicketCommentCommand, Result<UpdateTicketCommentResponse>>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<Result<UpdateTicketCommentResponse>> Handle(UpdateTicketCommentCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _context.Tickets
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken);

        // A ticket the caller may not change is reported as missing, so the API never confirms that
        // someone else's ticket exists.
        if (ticket is null || !ticket.CanModify(_currentUser))
            return Result.Failure<UpdateTicketCommentResponse>(TicketErrors.TicketNotFound);

        if (ticket.Status == TicketStatus.Closed)
            return Result.Failure<UpdateTicketCommentResponse>(TicketCommentErrors.CannotEditCommentOnClosedTicket);

        var comment = await _context.TicketComments
            .Include(c => c.Ticket)
            .FirstOrDefaultAsync(c => c.Id == request.CommentId && c.TicketId == request.TicketId, cancellationToken);

        if (comment is null)
            return Result.Failure<UpdateTicketCommentResponse>(TicketCommentErrors.CommentNotFound);

        if (!UserCanEditComment(comment))
            return Result.Failure<UpdateTicketCommentResponse>(TicketCommentErrors.CommentAccessDenied);

        comment.Ticket.UpdateComment(comment, request.Content, _currentUser.UserId!.Value);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(new UpdateTicketCommentResponse(
                comment.Id,
                comment.TicketId,
                comment.CreatedByUserId,
                comment.Content,
                comment.IsInternal,
                comment.CreatedAtUtc,
                comment.UpdatedAtUtc)
            );
    }

    private bool UserCanEditComment(TicketComment comment)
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
