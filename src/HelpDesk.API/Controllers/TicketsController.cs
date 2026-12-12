namespace HelpDesk.API.Controllers;

/// <summary>
/// Tickets: open one, list and filter them, move it through its workflow, and comment on it.
/// </summary>
/// <remarks>
/// Every action is scoped to the caller. A customer reaches only the tickets they opened, an agent
/// the unassigned queue plus their own tickets, an admin everything. A ticket outside that scope is
/// answered with `404`, so the API never confirms that someone else's ticket exists.
///
/// The workflow runs Open to InProgress to Resolved to Closed, and Closed back to Open through
/// reopen. Each step refuses a ticket in the wrong state with `409`.
/// </remarks>
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class TicketsController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    /// <summary>
    /// Returns one ticket with its category and its assignee.
    /// </summary>
    /// <remarks>
    /// A customer reaches only their own ticket, an agent the unassigned ones and their own, an
    /// admin any. A ticket outside that scope answers 404, so the API never confirms that it exists.
    /// </remarks>
    /// <param name="id">The id of the ticket.</param>
    /// <response code="200">The ticket.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="404">No ticket has this id, or it is not one the caller may see.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(GetTicketByIdResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetTicketByIdQuery(id), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// Lists the tickets the caller may see, one page at a time.
    /// </summary>
    /// <remarks>
    /// `search` matches the title and the description without regard to case. `sortBy` takes
    /// `CreatedAt`, `Title`, `Priority` or `Status`, and `descending` reverses it. A page size above
    /// what the server allows is clamped rather than rejected.
    /// </remarks>
    /// <param name="request">The filters, the sort and the page to return.</param>
    /// <response code="200">One page of tickets.</response>
    /// <response code="400">The page, the page size or the sort field is invalid.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    [HttpGet("")]
    [ProducesResponseType(typeof(PagedResult<GetTicketSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll([FromQuery] GetTicketsQuery request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// Opens a ticket for the signed-in user.
    /// </summary>
    /// <remarks>
    /// The ticket starts as Open and unassigned. The response carries its id and its status, and the
    /// `Location` header points at `GET /api/Tickets/{id}`.
    /// </remarks>
    /// <param name="request">The subject, the description, the category and the priority.</param>
    /// <response code="201">The ticket was opened.</response>
    /// <response code="400">A field is missing, too long, or the priority is not a known value.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="404">No category has the id in the body.</response>
    [HttpPost("")]
    [ProducesResponseType(typeof(CreateTicketResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<CreateTicketCommand>(), cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value)
            : result.ToProblem();
    }

    /// <summary>
    /// Changes the subject, the description, the priority or the category of a ticket.
    /// </summary>
    /// <remarks>
    /// A customer may edit their own ticket, an agent only one assigned to them, an admin any
    /// ticket. A closed ticket is read-only: reopen it first.
    /// </remarks>
    /// <param name="id">The id of the ticket.</param>
    /// <param name="request">The full new values, not a partial patch.</param>
    /// <response code="204">The ticket was updated.</response>
    /// <response code="400">A field is missing, too long, or the priority is not a known value.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller may see the ticket but not change it.</response>
    /// <response code="404">No ticket has this id, it is not one the caller may change, or no category has the id in the body.</response>
    /// <response code="409">The ticket is closed.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update([FromRoute] int id, [FromBody] UpdateTicketRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<UpdateTicketCommand>() with { Id = id }, cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    /// <summary>
    /// Assigns a ticket to an agent.
    /// </summary>
    /// <remarks>
    /// An agent claims work for themselves and only while the ticket is unassigned; an admin hands
    /// it to any agent. A closed ticket cannot be assigned, and the target user has to be an agent.
    /// </remarks>
    /// <param name="id">The id of the ticket.</param>
    /// <param name="request">The id of the agent who should own the ticket.</param>
    /// <response code="204">The ticket is now assigned to that agent.</response>
    /// <response code="400">The user id is missing or not positive.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is a customer, or an agent naming someone else.</response>
    /// <response code="404">No ticket or no user has that id.</response>
    /// <response code="409">The ticket is closed, already assigned, or the user is not an agent.</response>
    [Authorize(Roles = "Admin,Agent")]
    [HttpPost("{id:int}/assign")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assign([FromRoute] int id, [FromBody] AssignTicketRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<AssignTicketCommand>() with { TicketId = id }, cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    /// <summary>
    /// Moves an open ticket to InProgress.
    /// </summary>
    /// <remarks>
    /// Only the agent the ticket is assigned to, or an admin, can start it, and the ticket has to be
    /// assigned first.
    /// </remarks>
    /// <param name="id">The id of the ticket.</param>
    /// <response code="204">The ticket is now InProgress.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is a customer, or an agent who does not own the ticket.</response>
    /// <response code="404">No ticket has this id, or it is not one the caller may see.</response>
    /// <response code="409">The ticket is not Open, or nobody is assigned to it.</response>
    [Authorize(Roles = "Admin,Agent")]
    [HttpPost("{id:int}/startProgress")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> StartProgress([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new StartTicketProcessCommand(id), cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    /// <summary>
    /// Moves a ticket in progress to Resolved.
    /// </summary>
    /// <param name="id">The id of the ticket.</param>
    /// <response code="204">The ticket is now Resolved.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is a customer, or an agent who does not own the ticket.</response>
    /// <response code="404">No ticket has this id, or it is not one the caller may see.</response>
    /// <response code="409">The ticket is not InProgress.</response>
    [Authorize(Roles = "Admin,Agent")]
    [HttpPost("{id:int}/resolve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Resolve([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ResolveTicketCommand(id), cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    /// <summary>
    /// Closes a resolved ticket.
    /// </summary>
    /// <remarks>
    /// A closed ticket is read-only for everyone: it cannot be edited, assigned or commented on
    /// until it is reopened.
    /// </remarks>
    /// <param name="id">The id of the ticket.</param>
    /// <response code="204">The ticket is now Closed.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is a customer, or an agent who does not own the ticket.</response>
    /// <response code="404">No ticket has this id, or it is not one the caller may see.</response>
    /// <response code="409">The ticket is not Resolved.</response>
    [Authorize(Roles = "Admin,Agent")]
    [HttpPost("{id:int}/close")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Close([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new CloseTicketCommand(id), cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    /// <summary>
    /// Reopens a closed ticket, which puts it back to Open.
    /// </summary>
    /// <param name="id">The id of the ticket.</param>
    /// <response code="204">The ticket is Open again.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is a customer, or an agent who does not own the ticket.</response>
    /// <response code="404">No ticket has this id, or it is not one the caller may see.</response>
    /// <response code="409">The ticket is not Closed.</response>
    [Authorize(Roles = "Admin,Agent")]
    [HttpPost("{id:int}/reopen")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reopen([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ReopenTicketCommand(id), cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    /// <summary>
    /// Adds a comment to a ticket.
    /// </summary>
    /// <remarks>
    /// `isInternal` marks a note that only agents and admins see; a customer who asks for one is
    /// refused with `403`. A customer's own comments are always public. The caller has to be able to
    /// change the ticket, so an agent may comment only on a ticket assigned to them.
    /// </remarks>
    /// <param name="id">The id of the ticket.</param>
    /// <param name="request">The text of the comment, at most 2000 characters, and its visibility.</param>
    /// <response code="201">The comment was added.</response>
    /// <response code="400">The text is missing or longer than 2000 characters.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is a customer asking for an internal comment.</response>
    /// <response code="404">No ticket has this id, or it is not one the caller may change.</response>
    /// <response code="409">The ticket is closed.</response>
    [HttpPost("{id:int}/comments")]
    [ProducesResponseType(typeof(CreateTicketCommentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddComment([FromRoute] int id, [FromBody] CreateTicketCommentRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<CreateTicketCommentCommand>() with { TicketId = id }, cancellationToken);

        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : result.ToProblem();
    }

    /// <summary>
    /// Returns every recorded step of a ticket, oldest first.
    /// </summary>
    /// <remarks>
    /// Each row names the action (created, assigned, started, resolved, closed, reopened, comment
    /// added) and the user who took it. The list is not paged: a ticket carries a bounded history.
    /// </remarks>
    /// <param name="id">The id of the ticket.</param>
    /// <response code="200">The history of the ticket.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="404">No ticket has this id, or it is not one the caller may see.</response>
    [HttpGet("{id:int}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<GetTicketHistoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetTicketHistoryQuery(id), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// Lists the comments on a ticket, oldest first, one page at a time.
    /// </summary>
    /// <remarks>
    /// Internal comments are left out for a customer. Deleted comments never appear.
    /// </remarks>
    /// <param name="id">The id of the ticket.</param>
    /// <param name="request">The page and the page size.</param>
    /// <response code="200">One page of comments.</response>
    /// <response code="400">The page or the page size is invalid.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="404">No ticket has this id, or it is not one the caller may see.</response>
    [HttpGet("{id:int}/comments")]
    [ProducesResponseType(typeof(PagedResult<GetTicketCommentsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetComments([FromRoute] int id, [FromQuery] GetTicketCommentsQuery request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request with { TicketId = id }, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// Edits a comment.
    /// </summary>
    /// <remarks>
    /// The author may edit their own comment and an admin may edit any. The ticket has to be
    /// modifiable by the caller, and a comment on a closed ticket is read-only.
    /// </remarks>
    /// <param name="ticketId">The id of the ticket.</param>
    /// <param name="commentId">The id of the comment.</param>
    /// <param name="request">The new text, at most 2000 characters.</param>
    /// <response code="200">The comment as it now stands.</response>
    /// <response code="400">The text is missing or longer than 2000 characters.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is neither the author nor an admin.</response>
    /// <response code="404">No ticket or no comment has that id, or the ticket is not one the caller may change.</response>
    /// <response code="409">The ticket is closed.</response>
    [HttpPatch("{ticketId:int}/comments/{commentId:int}")]
    [ProducesResponseType(typeof(UpdateTicketCommentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateComment([FromRoute] int ticketId, [FromRoute] int commentId, [FromBody] UpdateTicketCommentRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<UpdateTicketCommentCommand>() with { TicketId = ticketId, CommentId = commentId }, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// Deletes a comment.
    /// </summary>
    /// <remarks>
    /// The author may delete their own comment and an admin may delete any. The row is kept and
    /// marked deleted, so the history of the ticket stays complete.
    /// </remarks>
    /// <param name="ticketId">The id of the ticket.</param>
    /// <param name="commentId">The id of the comment.</param>
    /// <response code="204">The comment was deleted.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is neither the author nor an admin.</response>
    /// <response code="404">No ticket or no comment has that id, or the ticket is not one the caller may change.</response>
    /// <response code="409">The ticket is closed.</response>
    [HttpDelete("{ticketId:int}/comments/{commentId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteComment([FromRoute] int ticketId, [FromRoute] int commentId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new DeleteTicketCommentCommand(ticketId, commentId), cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToProblem();
    }
}
