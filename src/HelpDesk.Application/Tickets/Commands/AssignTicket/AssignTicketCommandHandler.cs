namespace HelpDesk.Application.Tickets.Commands.AssignTicket;

public class AssignTicketCommandHandler(IApplicationDbContext context, ICurrentUserService currentUser) : IRequestHandler<AssignTicketCommand, Result>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<Result> Handle(AssignTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken);

        // A ticket the caller may not see is reported as missing, so the API never confirms that
        // someone else's ticket exists.
        if (ticket is null || !ticket.CanAccess(_currentUser))
            return Result.Failure(TicketErrors.TicketNotFound);

        var isAdmin = _currentUser.IsInRole(UserRole.Admin);
        var isAgent = _currentUser.IsInRole(UserRole.Agent);

        if (!isAdmin && !isAgent)
            return Result.Failure(TicketErrors.CannotAssignToOthers);

        // An agent claims work for themselves; an admin hands a ticket to whoever should own it.
        // CanClaim carries the rest: nobody assigns a closed ticket, and an agent may only take one
        // that is still unassigned. Without this an agent could take over any ticket by id.
        if (!isAdmin && request.UserId != _currentUser.UserId)
            return Result.Failure(TicketErrors.CannotAssignToOthers);

        if (!ticket.CanClaim(_currentUser))
            return Result.Failure(ticket.Status == TicketStatus.Closed
                ? TicketErrors.CannotAssignClosed
                : TicketErrors.TicketAlreadyAssigned);

        var user = await _context.Users.FirstOrDefaultAsync(a => a.Id == request.UserId, cancellationToken);

        if (user is null)
            return Result.Failure(AgentErrors.AgentNotFound);

        if (!user.IsAgent())
        {
            return Result.Failure(
                TicketErrors.UserIsNotAnAgent);
        }

        ticket.Assign(request.UserId, _currentUser.UserId!.Value);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
