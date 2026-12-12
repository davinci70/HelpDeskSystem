namespace HelpDesk.Application.Categories.Queries.GetCategories;

/// <summary>
/// One category in the picker a ticket form renders.
/// </summary>
/// <param name="Id">The id to send as categoryId when a ticket is opened or edited.</param>
/// <param name="Name">The name shown to the user.</param>
public sealed record CategoryListItemResponse(int Id, string Name);
