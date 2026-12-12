namespace HelpDesk.Application.Users.Queries.GetUsers;

/// <summary>
/// One account, as the admin user list shows it.
/// </summary>
/// <param name="Id">The id to send as userId when a ticket is assigned.</param>
/// <param name="FullName">The name shown on the tickets and comments of this user.</param>
/// <param name="Email">The email the account was registered with.</param>
/// <param name="Role">1 Customer, 2 Agent, 3 Admin.</param>
public sealed record UserListItemResponse(int Id, string FullName, string Email, UserRole Role);
