namespace HelpDesk.Application.Tickets.Commands.ReopenTicket;

public class ReopenTicketCommandHandler(IApplicationDbContext context, ICurrentUserService currentUser) : IRequestHandler<ReopenTicketCommand, Result>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<Result> Handle(ReopenTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _context.Tickets.FirstOrDefaultAsync(x => x.Id == request.TicketId, cancellationToken);

        // A ticket the caller may not see is reported as missing, so the API never confirms that
        // someone else's ticket exists.
        if (ticket is null || !ticket.CanAccess(_currentUser))
            return Result.Failure(TicketErrors.TicketNotFound);

        if (ticket.Reopen(_currentUser.UserId!.Value) == TicketTransitionResult.InvalidStatus)
            return Result.Failure(TicketErrors.CannotReopen);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
