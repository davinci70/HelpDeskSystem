using HelpDesk.Application.NotificationDevices.Commands.RegisterNotificationDevice;

namespace HelpDesk.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class NotificationDevicesController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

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
