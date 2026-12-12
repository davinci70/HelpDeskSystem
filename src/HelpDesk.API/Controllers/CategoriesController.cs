namespace HelpDesk.API.Controllers;

/// <summary>
/// The categories a ticket is filed under. Every signed-in user may list them, because opening a
/// ticket needs a category id; only an admin may add, rename or delete one.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class CategoriesController : ControllerBase
{
    private readonly ISender _sender;

    public CategoriesController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Lists the categories a ticket can be filed under.
    /// </summary>
    /// <remarks>
    /// Ordered by name. The list is not paged: there are few categories and a client needs all of
    /// them to render a picker.
    /// </remarks>
    /// <response code="200">Every category in the system.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    // Creating a ticket needs a category id, so every signed-in user has to be able to list them.
    [HttpGet("")]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetCategoriesQuery(), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// Adds a category. Admin only.
    /// </summary>
    /// <param name="request">The name of the new category, at most 100 characters.</param>
    /// <response code="201">The category was created.</response>
    /// <response code="400">The name is missing or longer than 100 characters.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="409">A category with this name already exists.</response>
    [Authorize(Roles = "Admin")]
    [HttpPost("")]
    [ProducesResponseType(typeof(CreateCategoryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(request.Adapt<CreateCategoryCommand>(), cancellationToken);

        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : result.ToProblem();
    }

    /// <summary>
    /// Renames a category. Admin only.
    /// </summary>
    /// <param name="id">The id of the category.</param>
    /// <param name="request">The new name, at most 100 characters.</param>
    /// <response code="204">The category was renamed.</response>
    /// <response code="400">The name is missing or longer than 100 characters.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="404">No category has this id.</response>
    /// <response code="409">Another category already carries this name.</response>
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Rename([FromRoute] int id, [FromBody] CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new UpdateCategoryCommand(id, request.Name), cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToProblem();
    }

    /// <summary>
    /// Deletes a category. Admin only.
    /// </summary>
    /// <param name="id">The id of the category.</param>
    /// <response code="204">The category was deleted.</response>
    /// <response code="401">No token was sent, or the token is expired or invalid.</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="404">No category has this id.</response>
    /// <response code="409">Tickets are still filed under this category.</response>
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new DeleteCategoryCommand(id), cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToProblem();
    }
}
