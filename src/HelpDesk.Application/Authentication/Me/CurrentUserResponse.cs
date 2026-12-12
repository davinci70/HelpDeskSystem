namespace HelpDesk.Application.Authentication.Me;

/// <summary>
/// What <c>GET /api/Auth/me</c> answers with, as a type the document can describe.
/// </summary>
/// <summary>
/// The account the current token belongs to.
/// </summary>
/// <param name="UserId">The id of the signed-in user.</param>
/// <param name="Email">The email the account was registered with.</param>
/// <param name="FullName">The name shown on the tickets and comments of this user.</param>
/// <param name="Role">Customer, Agent or Admin. It decides what the rest of the API allows.</param>
public sealed record CurrentUserResponse(int? UserId, string? Email, string? FullName, string? Role);
