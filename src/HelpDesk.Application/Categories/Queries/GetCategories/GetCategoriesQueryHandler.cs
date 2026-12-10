namespace HelpDesk.Application.Categories.Queries.GetCategories;

/// <summary>
/// Every category, for any signed-in user. Creating a ticket needs a category id, and until this
/// query existed there was no way for a client to discover one.
/// </summary>
public sealed class GetCategoriesQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetCategoriesQuery, Result<IReadOnlyList<CategoryListItemResponse>>>
{
    private readonly IApplicationDbContext _context = context;

    public async Task<Result<IReadOnlyList<CategoryListItemResponse>>> Handle(
        GetCategoriesQuery request,
        CancellationToken cancellationToken)
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ProjectToType<CategoryListItemResponse>()
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CategoryListItemResponse>>(categories);
    }
}
