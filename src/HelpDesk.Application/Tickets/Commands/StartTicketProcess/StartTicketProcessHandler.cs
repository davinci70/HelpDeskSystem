namespace HelpDesk.Application.Tickets.Commands.StartTicketProcess;

public sealed class StartTicketProcessHandler(IApplicationDbContext context, ICurrentUserService _currentUser)
    : IRequestHandler<StartTicketProcessCommand, Result>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = _currentUser;

    public async Task<Result> Handle(StartTicketProcessCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _context.Tickets.FirstOrDefaultAsync(x => x.Id == request.TicketId, cancellationToken);

        // A ticket the caller may not see is reported as missing, so the API never confirms that
        // someone else's ticket exists.
        if (ticket is null || !ticket.CanAccess(_currentUser))
            return Result.Failure(TicketErrors.TicketNotFound);

        var transitionResult = ticket.StartProgress(_currentUser.UserId!.Value);

        if (transitionResult == TicketTransitionResult.InvalidStatus)
            return Result.Failure(TicketErrors.CannotStart);

        if (transitionResult == TicketTransitionResult.NotAssigned)
            return Result.Failure(TicketErrors.NotAssigned);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
