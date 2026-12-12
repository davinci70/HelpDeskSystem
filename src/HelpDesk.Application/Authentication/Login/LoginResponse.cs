namespace HelpDesk.Application.Authentication.Login;

/// <summary>
/// The body <c>POST /api/Auth/login</c> answers with. It used to return the bare token as text,
/// which no client could parse without guessing and which left the document with no schema.
/// </summary>
/// <summary>
/// The token to authenticate every other call with.
/// </summary>
/// <param name="Token">The JWT to send as the bearer token.</param>
/// <param name="TokenType">Always Bearer.</param>
public sealed record LoginResponse(string Token, string TokenType);
