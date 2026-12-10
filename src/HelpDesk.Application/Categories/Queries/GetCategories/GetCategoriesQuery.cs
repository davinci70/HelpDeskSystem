namespace HelpDesk.Application.Categories.Queries.GetCategories;

public sealed record GetCategoriesQuery : IQuery<IReadOnlyList<CategoryListItemResponse>>;
