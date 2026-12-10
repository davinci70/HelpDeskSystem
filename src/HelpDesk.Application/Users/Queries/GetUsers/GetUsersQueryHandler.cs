namespace HelpDesk.Application.Users.Queries.GetUsers;

/// <summary>
/// The people who can own a ticket, so an admin can find the id that assigning needs instead of
/// guessing it.
/// </summary>
public sealed class GetUsersQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetUsersQuery, Result<IReadOnlyList<UserListItemResponse>>>
{
    private readonly IApplicationDbContext _context = context;

    public async Task<Result<IReadOnlyList<UserListItemResponse>>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.Users.AsNoTracking();

        if (request.Role is not null)
            query = query.Where(u => u.Role == request.Role);

        var users = await query
            .OrderBy(u => u.FullName)
            .ProjectToType<UserListItemResponse>()
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<UserListItemResponse>>(users);
    }
}
