namespace HelpDesk.Application.Users.Queries.GetUsers;

public sealed record GetUsersQuery(UserRole? Role = null) : IQuery<IReadOnlyList<UserListItemResponse>>;
