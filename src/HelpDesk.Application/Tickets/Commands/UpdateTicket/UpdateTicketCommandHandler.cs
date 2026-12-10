using HelpDesk.Application.Errors;

namespace HelpDesk.Application.Tickets.Commands.UpdateTicket;

public class UpdateTicketCommandHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<UpdateTicketCommand, Result>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<Result> Handle(UpdateTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);

        // A ticket the caller may not change is reported as missing, so the API never confirms that
        // someone else's ticket exists.
        if (ticket is null || !ticket.CanModify(_currentUser))
            return Result.Failure(TicketErrors.TicketNotFound);

        // Comments are already refused on a closed ticket, so edits are too: the documented way to
        // work on a closed ticket again is to reopen it first.
        if (ticket.Status == TicketStatus.Closed)
            return Result.Failure(TicketErrors.CannotEditClosed);

        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);

        if (category is null)
            return Result.Failure(CategoryErrors.CategoryNotFound);

        ticket.Update(
            request.Title,
            request.Description,
            request.Priority,
            request.CategoryId,
            _currentUser.UserId);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
