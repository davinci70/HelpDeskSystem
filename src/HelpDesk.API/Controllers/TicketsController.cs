namespace HelpDesk.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class TicketsController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetTicketByIdQuery(id), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    [HttpGet("")]
    public async Task<IActionResult> GetAll([FromQuery] GetTicketsQuery request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    [HttpPost("")]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<CreateTicketCommand>(), cancellationToken);
        return result.IsSuccess ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value) : result.ToProblem();
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update([FromRoute] int id, [FromBody] UpdateTicketRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<UpdateTicketCommand>() with { Id = id }, cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    [Authorize(Roles = "Admin,Agent")]
    [HttpPost("{id:int}/assign")]
    public async Task<IActionResult> Assign([FromRoute] int id, [FromBody] AssignTicketRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<AssignTicketCommand>() with { TicketId = id }, cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    [Authorize(Roles = "Admin,Agent")]
    [HttpPost("{id:int}/startProgress")]
    public async Task<IActionResult> StartProgress([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new StartTicketProcessCommand(id), cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblem();
    }
    
    [Authorize(Roles = "Admin,Agent")]
    [HttpPost("{id:int}/resolve")]
    public async Task<IActionResult> Resolve([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ResolveTicketCommand(id), cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblem();
    }
    
    [Authorize(Roles = "Admin,Agent")]
    [HttpPost("{id:int}/close")]
    public async Task<IActionResult> Close([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new CloseTicketCommand(id), cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblem();
    }
    
    [Authorize(Roles = "Admin,Agent")]
    [HttpPost("{id:int}/reopen")]
    public async Task<IActionResult> Reopen([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ReopenTicketCommand(id), cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    [HttpPost("{id:int}/comments")]
    public async Task<IActionResult> AddComment([FromRoute] int id, [FromBody] CreateTicketCommentRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<CreateTicketCommentCommand>() with { TicketId = id }, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : result.ToProblem();
    }

    [HttpGet("{id:int}/history")]
    public async Task<IActionResult> GetHistory([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetTicketHistoryQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    [HttpGet("{id:int}/comments")]
    public async Task<IActionResult> GetComments([FromRoute] int id, [FromQuery] GetTicketCommentsQuery request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request with { TicketId = id }, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    [HttpPatch("{ticketId:int}/comments/{commentId:int}")]
    public async Task<IActionResult> UpdateComment([FromRoute] int ticketId, [FromRoute] int commentId, [FromBody] UpdateTicketCommentRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<UpdateTicketCommentCommand>() with { TicketId = ticketId, CommentId = commentId }, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    [HttpDelete("{ticketId:int}/comments/{commentId:int}")]
    public async Task<IActionResult> DeleteComment([FromRoute] int ticketId, [FromRoute] int commentId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new DeleteTicketCommentCommand(ticketId, commentId), cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblem();
    }
}
