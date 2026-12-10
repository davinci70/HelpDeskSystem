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
            .Include(t => t.Assignee)
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);

        if (ticket is null || !ticket.CanAccess(_currentUser))
            return Result.Failure<GetTicketByIdResponse>(TicketErrors.TicketNotFound);

        return Result.Success(ticket.Adapt<GetTicketByIdResponse>());
    }
}
