namespace HelpDesk.Application.Categories.Commands.UpdateCategory;

/// <summary>
/// Renames a category. <see cref="Category.Rename"/> already existed and was covered by the domain
/// tests, but nothing could reach it over the API.
/// </summary>
public sealed class UpdateCategoryCommandHandler(IApplicationDbContext context)
    : IRequestHandler<UpdateCategoryCommand, Result>
{
    private readonly IApplicationDbContext _context = context;

    public async Task<Result> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (category is null)
            return Result.Failure(CategoryErrors.CategoryNotFound);

        var name = request.Name.Trim();

        var nameTaken = await _context.Categories
            .AnyAsync(c => c.Id != request.Id && c.Name == name, cancellationToken);

        if (nameTaken)
            return Result.Failure(CategoryErrors.AlreadyExists);

        category.Rename(name);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
