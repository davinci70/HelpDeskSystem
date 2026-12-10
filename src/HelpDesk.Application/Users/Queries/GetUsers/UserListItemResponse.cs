namespace HelpDesk.Application.Users.Queries.GetUsers;

public sealed record UserListItemResponse(int Id, string FullName, string Email, UserRole Role);
