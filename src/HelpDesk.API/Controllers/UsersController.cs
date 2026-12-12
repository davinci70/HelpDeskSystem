namespace HelpDesk.API.Controllers;

/// <summary>
/// The accounts in the system. Assigning a ticket needs a user id, and this is where an admin finds
/// the agents who can own one.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public sealed class UsersController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    /// <summary>
    /// Lists the users, optionally only those in one role.
    /// </summary>
    /// <remarks>
    /// Assigning a ticket needs a user id, and there was no way to discover one. An admin filters
    /// by role to get the agents who can own a ticket.
    /// </remarks>
    /// <param name="role">The role to keep: 1 Customer, 2 Agent, 3 Admin. Omit it for every user.</param>
    /// <response code="200">The matching users, ordered by full name.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is not an admin.</response>
    [HttpGet("")]
    [ProducesResponseType(typeof(IReadOnlyList<UserListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll([FromQuery] UserRole? role, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetUsersQuery(role), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }
}
