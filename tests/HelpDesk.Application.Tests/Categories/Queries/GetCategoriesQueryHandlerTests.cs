using FluentAssertions;
using HelpDesk.Application.Categories.Queries.GetCategories;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Application.Tests.Categories.Queries;

public sealed class GetCategoriesQueryHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnEveryCategoryOrderedByName()
    {
        await using var context = CreateContext();

        context.Categories.AddRange(
            Category.Create("Hardware"),
            Category.Create("Billing"),
            Category.Create("Access and accounts"));

        await context.SaveChangesAsync();

        var handler = new GetCategoriesQueryHandler(context);

        var result = await handler.Handle(new GetCategoriesQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(3);
        result.Value.Select(c => c.Name).Should().ContainInOrder("Access and accounts", "Billing", "Hardware");
        result.Value.Should().OnlyContain(c => c.Id > 0);
    }

    [Fact]
    public async Task Handle_ShouldReturnAnEmptyList_WhenThereAreNoCategories()
    {
        await using var context = CreateContext();

        var handler = new GetCategoriesQueryHandler(context);

        var result = await handler.Handle(new GetCategoriesQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }
}
