using HelpDesk.Application.NotificationDevices.Commands.RegisterNotificationDevice;

namespace HelpDesk.API.Controllers;

/// <summary>
/// The device tokens that receive push notifications about a ticket.
/// </summary>
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class NotificationDevicesController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    /// <summary>
    /// Stores the Firebase token of the caller's device.
    /// </summary>
    /// <remarks>
    /// Calling it again with the same token keeps one row, and a token that was registered to
    /// another account is moved to the caller. Push notifications are off when the deployment has
    /// no Firebase credentials, and the token is then simply stored.
    /// </remarks>
    /// <param name="command">The Firebase registration token of the device.</param>
    /// <response code="200">The device is registered for the caller.</response>
    /// <response code="400">The token is missing or longer than 500 characters.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Register([FromBody] RegisterNotificationDeviceCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess ? Ok() : result.ToProblem();
    }
}
