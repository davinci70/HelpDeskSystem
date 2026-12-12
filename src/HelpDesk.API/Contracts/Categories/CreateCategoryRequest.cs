namespace HelpDesk.API.Contracts.Categories;

/// <summary>
/// The body of <c>POST /api/Categories</c> and <c>PUT /api/Categories/{id}</c>.
/// </summary>
/// <param name="Name">The name of the category, at most 100 characters.</param>
public sealed record CreateCategoryRequest(string Name);
