namespace HelpDesk.Application.TicketComments.Queries;

public sealed class GetTicketCommentsQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<GetTicketCommentsQuery, Result<PagedResult<GetTicketCommentsResponse>>>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<Result<PagedResult<GetTicketCommentsResponse>>> Handle(GetTicketCommentsQuery request, CancellationToken cancellationToken)
    {
        var ticket = await _context.Tickets
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken);

        if (ticket is null || !ticket.CanAccess(_currentUser))
            return Result.Failure<PagedResult<GetTicketCommentsResponse>>(TicketErrors.TicketNotFound);

        var query = _context.TicketComments
            .ApplyCommentVisibility(_currentUser)
            .AsNoTracking();

        var comments = await query
            .Where(t => t.TicketId == request.TicketId && t.DeletedAtUtc == null)
            .OrderBy(tc => tc.CreatedAtUtc)
            .ThenBy(tc => tc.Id)
            .Select(tc => new GetTicketCommentsResponse(
                tc.Id,
                tc.TicketId,             
                tc.CreatedByUserId,
                tc.CreatedByUser.FullName,
                tc.Content,
                tc.IsInternal,
                tc.CreatedAtUtc,
                tc.UpdatedAtUtc
            ))
            .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);

        return Result.Success(comments);
    }
}
