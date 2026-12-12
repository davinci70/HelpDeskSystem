namespace HelpDesk.Application.Authentication.Register;

/// <summary>
/// The account that <c>POST /api/Auth/register</c> created.
/// </summary>
/// <param name="Id">The id of the new account.</param>
/// <param name="FullName">The name the account was registered with.</param>
/// <param name="Email">The email the account was registered with.</param>
public record RegisterResponse(
    int Id,
    string FullName,
    string Email
);
