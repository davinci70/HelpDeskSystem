using FluentAssertions;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Application.Users.Queries.GetUsers;
using HelpDesk.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Application.Tests.Users.Queries;

public sealed class GetUsersQueryHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnOnlyAgents_WhenTheRoleIsAgent()
    {
        await using var context = CreateContext();
        await SeedAsync(context);

        var handler = new GetUsersQueryHandler(context);

        var result = await handler.Handle(new GetUsersQuery(UserRole.Agent), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
        result.Value.Should().OnlyContain(u => u.Role == UserRole.Agent);
        result.Value.Select(u => u.FullName).Should().ContainInOrder("Mona Agent", "Omar Agent");
    }

    [Fact]
    public async Task Handle_ShouldReturnEveryone_WhenNoRoleIsGiven()
    {
        await using var context = CreateContext();
        await SeedAsync(context);

        var handler = new GetUsersQueryHandler(context);

        var result = await handler.Handle(new GetUsersQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(4);
    }

    private static async Task SeedAsync(TestApplicationDbContext context)
    {
        context.Users.AddRange(
            User.Create("Dana Admin", "dana@test.com", "hashed-password", UserRole.Admin),
            User.Create("Omar Agent", "omar@test.com", "hashed-password", UserRole.Agent),
            User.Create("Mona Agent", "mona@test.com", "hashed-password", UserRole.Agent),
            User.Create("Sara Customer", "sara@test.com", "hashed-password"));

        await context.SaveChangesAsync();
    }

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }
}
