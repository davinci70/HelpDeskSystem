namespace HelpDesk.Application.Tickets.Commands.ResolveTicket;

public class ResolveTicketCommandHandler(IApplicationDbContext context, ICurrentUserService currentUser) : IRequestHandler<ResolveTicketCommand, Result>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<Result> Handle(ResolveTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket =  await _context.Tickets.FirstOrDefaultAsync(x => x.Id == request.TicketId, cancellationToken);

        // A ticket the caller may not see is reported as missing, so the API never confirms that
        // someone else's ticket exists.
        if (ticket is null || !ticket.CanAccess(_currentUser))
            return Result.Failure(TicketErrors.TicketNotFound);

        var result = ticket.Resolve(_currentUser.UserId!.Value);

        if (result == TicketTransitionResult.InvalidStatus)
            return Result.Failure(TicketErrors.CannotResolve);

        await _context.SaveChangesAsync(cancellationToken);
         
        return Result.Success();
    }
}
