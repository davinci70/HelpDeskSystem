using HelpDesk.Application.Common.Interfaces;

namespace HelpDesk.API.Controllers;

/// <summary>
/// Registration, sign-in, and the identity behind the token the caller is holding.
/// </summary>
[Route("api/[controller]")]
[ApiController]
public class AuthController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    /// <summary>
    /// Creates a customer account.
    /// </summary>
    /// <remarks>
    /// Every account created here is a Customer. Agent and Admin accounts are seeded with the demo
    /// data or handed out by an admin. The password is stored as a hash and is never returned.
    /// </remarks>
    /// <param name="command">The full name, email and password of the new account.</param>
    /// <response code="201">The account was created.</response>
    /// <response code="400">The full name, the email or the password is missing or malformed.</response>
    /// <response code="409">An account with this email already exists.</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : result.ToProblem();
    }

    /// <summary>
    /// Exchanges an email and a password for a bearer token.
    /// </summary>
    /// <remarks>
    /// Send the token back as `Authorization: Bearer {token}`. It is a JWT that carries the user id,
    /// the email and the role, and it expires after 60 minutes by default
    /// (`Jwt:ExpirationInMinutes`).
    /// </remarks>
    /// <param name="command">The email and password of the account.</param>
    /// <response code="200">The credentials were accepted and the token is in the body.</response>
    /// <response code="400">The email or the password is missing or malformed.</response>
    /// <response code="401">The email and password do not belong to an account.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// Returns the id, email, full name and role carried by the current token.
    /// </summary>
    /// <remarks>
    /// This is the cheapest way for a client to check that a stored token is still valid, and it
    /// answers with the role that decides what the rest of the API will allow.
    /// </remarks>
    /// <param name="currentUser">The identity the token was resolved to.</param>
    /// <response code="200">The account behind the token.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(CurrentUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public IActionResult Me([FromServices] ICurrentUserService currentUser)
    {
        return Ok(new CurrentUserResponse(
            currentUser.UserId,
            currentUser.Email,
            currentUser.FullName,
            currentUser.Role));
    }
}
