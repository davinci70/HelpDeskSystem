namespace HelpDesk.Application.Authentication.Login;

/// <summary>
/// The body of <c>POST /api/Auth/login</c>.
/// </summary>
/// <param name="Email">The email the account was registered with.</param>
/// <param name="Password">The password of the account.</param>
public sealed record LoginCommand(
    string Email,
    string Password
) : IRequest<Result<LoginResponse>>;
