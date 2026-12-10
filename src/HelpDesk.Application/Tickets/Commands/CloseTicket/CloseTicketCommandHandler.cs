namespace HelpDesk.Application.Tickets.Commands.CloseTicket;

public class CloseTicketCommandHandler(IApplicationDbContext context, ICurrentUserService currentUser) : IRequestHandler<CloseTicketCommand, Result>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<Result> Handle(CloseTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _context.Tickets.FirstOrDefaultAsync(x => x.Id == request.TicketId, cancellationToken);

        // A ticket the caller may not see is reported as missing, so the API never confirms that
        // someone else's ticket exists.
        if (ticket is null || !ticket.CanAccess(_currentUser))
            return Result.Failure(TicketErrors.TicketNotFound);

        if (ticket.Close(_currentUser.UserId!.Value) == TicketTransitionResult.InvalidStatus)
            return Result.Failure(TicketErrors.CannotClose);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
