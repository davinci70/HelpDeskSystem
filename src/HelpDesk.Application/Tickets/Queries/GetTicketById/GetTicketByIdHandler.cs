using HelpDesk.Application.Errors;

namespace HelpDesk.Application.Tickets.Queries.GetTicketById;

public class GetTicketByIdHandler(IApplicationDbContext context, ICurrentUserService currentUser) : IRequestHandler<GetTicketByIdQuery, Result<GetTicketByIdResponse>>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<Result<GetTicketByIdResponse>> Handle(GetTicketByIdQuery request, CancellationToken cancellationToken)
    {
         var ticket = await _context.Tickets
            .AsNoTracking()
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);

        if (ticket is null)
            return Result.Failure<GetTicketByIdResponse>(TicketErrors.TicketNotFound);

        // A customer may only read tickets they created.
        if (_currentUser.IsInRole(UserRole.Customer) && ticket.CreatedByUserId != _currentUser.UserId)
            return Result.Failure<GetTicketByIdResponse>(TicketErrors.TicketNotFound);

        return Result.Success(ticket.Adapt<GetTicketByIdResponse>());
    }
}
