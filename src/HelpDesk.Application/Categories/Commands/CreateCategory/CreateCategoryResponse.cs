namespace HelpDesk.Application.Categories.Commands.CreateCategory;

/// <summary>
/// The category that was created.
/// </summary>
/// <param name="Id">The id of the new category.</param>
/// <param name="Name">Its name.</param>
public sealed record CreateCategoryResponse(
    int Id, 
    string Name
);
