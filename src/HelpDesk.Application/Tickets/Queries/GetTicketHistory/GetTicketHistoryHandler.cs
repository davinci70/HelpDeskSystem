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
        if (!await UserHasAccessToTicket(request.TicketId, cancellationToken))
            return Result.Failure<IReadOnlyList<GetTicketHistoryResponse>>(TicketErrors.TicketNotFound);

        // The history is a timeline, so it is returned whole and in order rather than paged.
        var rows = await _context.TicketHistories
            .AsNoTracking()
            .Where(h => h.TicketId == request.TicketId)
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
                h.CreatedAt
            })
            .ToListAsync(cancellationToken);

        IReadOnlyList<GetTicketHistoryResponse> history = rows
            .Select(row => new GetTicketHistoryResponse(
                row.Id,
                row.TicketId,
                row.Type.ToString(),
                row.Description,
                row.ActionByUserId,
                row.ActionByUserFullName,
                row.TicketCommentId,
                row.CreatedAt))
            .ToList();

        return Result.Success(history);
    }

    private async Task<bool> UserHasAccessToTicket(int ticketId, CancellationToken cancellationToken)
    {
        var ticket = await _context.Tickets
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
            return false;

        return _currentUser.Role switch
        {
            nameof(UserRole.Admin)
                => true,

            nameof(UserRole.Customer)
                => ticket.CreatedByUserId == _currentUser.UserId,

            nameof(UserRole.Agent)
                => true,

            _ => false
        };
    }
}
