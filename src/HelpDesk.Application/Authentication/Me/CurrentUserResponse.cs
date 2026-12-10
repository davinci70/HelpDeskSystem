namespace HelpDesk.Application.Authentication.Me;

/// <summary>
/// What <c>GET /api/Auth/me</c> answers with, as a type the document can describe.
/// </summary>
public sealed record CurrentUserResponse(int? UserId, string? Email, string? FullName, string? Role);
