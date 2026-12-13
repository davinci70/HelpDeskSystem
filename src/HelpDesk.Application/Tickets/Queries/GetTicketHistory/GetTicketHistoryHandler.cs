namespace HelpDesk.Application.Tickets.Queries.GetTicketHistory;

public sealed class GetTicketHistoryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<GetTicketHistoryQuery, Result<IReadOnlyList<GetTicketHistoryResponse>>>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<Result<IReadOnlyList<GetTicketHistoryResponse>>> Handle(
        GetTicketHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var ticket = await _context.Tickets
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken);

        if (ticket is null || !ticket.CanAccess(_currentUser))
            return Result.Failure<IReadOnlyList<GetTicketHistoryResponse>>(TicketErrors.TicketNotFound);

        // The history is a timeline, so it is returned whole and in order rather than paged.
        var query = _context.TicketHistories
            .AsNoTracking()
            .Where(h => h.TicketId == request.TicketId);

        if (_currentUser.IsInRole(UserRole.Customer))
        {
            var visibleComments = _context.TicketComments
                .ApplyCommentVisibility(_currentUser);

            query = query.Where(h =>
                h.TicketCommentId == null ||
                visibleComments.Any(c =>
                    c.Id == h.TicketCommentId && c.TicketId == h.TicketId));
        }

        var rows = await query
            .OrderBy(h => h.CreatedAt)
            .ThenBy(h => h.Id)
            .Select(h => new
            {
                h.Id,
                h.TicketId,
                h.Type,
                h.Description,
                h.ActionByUserId,
                ActionByUserFullName = h.ActionByUserId == null
                    ? null
                    : _context.Users
                        .Where(u => u.Id == h.ActionByUserId)
                        .Select(u => u.FullName)
                        .FirstOrDefault(),
                h.TicketCommentId,
                CreatedAtUtc = h.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Result.Success(rows.Adapt<IReadOnlyList<GetTicketHistoryResponse>>());
    }
}
