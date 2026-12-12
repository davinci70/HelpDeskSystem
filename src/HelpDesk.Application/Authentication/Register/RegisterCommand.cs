namespace HelpDesk.Application.Authentication.Register;

/// <summary>
/// The body of <c>POST /api/Auth/register</c>.
/// </summary>
/// <param name="FullName">The name shown on the tickets and comments of this user, at most 150 characters.</param>
/// <param name="Email">The email to sign in with, at most 150 characters. It has to be unused.</param>
/// <param name="Password">At least 8 characters. It is stored as a hash.</param>
public record RegisterCommand(
    string FullName,
    string Email,
    string Password
) : ICommand<RegisterResponse>; 
