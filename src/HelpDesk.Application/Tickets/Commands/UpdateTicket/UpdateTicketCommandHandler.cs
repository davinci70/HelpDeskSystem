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

        // A ticket the caller is not allowed to touch is reported as missing, so the API never
        // confirms that someone else's ticket exists.
        if (ticket is null || !ticket.CanAccess(_currentUser))
            return Result.Failure(TicketErrors.TicketNotFound);

        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);

        if (category is null)
            return Result.Failure(TicketErrors.CategoryNotFound);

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
