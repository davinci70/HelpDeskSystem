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

        if (ticket is null || !ticket.CanAccess(_currentUser))
            return Result.Failure<UpdateTicketCommentResponse>(TicketErrors.TicketNotFound);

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
        return _currentUser.Role switch
        {
            nameof(UserRole.Admin)
                => true,

            nameof(UserRole.Customer)
                => comment.CreatedByUserId == _currentUser.UserId,

            nameof(UserRole.Agent)
                => (comment.Ticket.AssigneeId != _currentUser.UserId && comment.CreatedByUserId == _currentUser.UserId && comment.IsInternal)
                    || (comment.Ticket.AssigneeId == _currentUser.UserId && comment.CreatedByUserId == _currentUser.UserId),

            _ => false
        };
    }
}
