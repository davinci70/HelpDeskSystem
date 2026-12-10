using FluentAssertions;
using HelpDesk.Application.Authentication.Login;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Application.Errors;
using HelpDesk.Application.Tests.Common;
using HelpDesk.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace HelpDesk.Application.Tests.Authentication.Login;

public sealed class LoginCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnATokenInAJsonBody()
    {
        await using var context = CreateContext();

        context.Users.Add(User.Create("Sara Customer", "sara@test.com", "stored-hash"));
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, verified: true, token: "signed-token");

        var result = await handler.Handle(new LoginCommand("sara@test.com", "Passw0rd!"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Token.Should().Be("signed-token");
        result.Value.TokenType.Should().Be("Bearer");
    }

    [Fact]
    public async Task Handle_ShouldReturnInvalidCredentials_WhenThePasswordDoesNotMatch()
    {
        await using var context = CreateContext();

        context.Users.Add(User.Create("Sara Customer", "sara@test.com", "stored-hash"));
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, verified: false, token: "signed-token");

        var result = await handler.Handle(new LoginCommand("sara@test.com", "wrong"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.InvalidCredentials);
    }

    private static LoginCommandHandler CreateHandler(TestApplicationDbContext context, bool verified, string token)
    {
        var passwordHasher = new Mock<IPasswordHasher>();
        passwordHasher.Setup(x => x.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(verified);

        var jwtProvider = new Mock<IJwtProvider>();
        jwtProvider.Setup(x => x.Generate(It.IsAny<User>())).Returns(token);

        return new LoginCommandHandler(context, passwordHasher.Object, jwtProvider.Object);
    }

    private static TestApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestApplicationDbContext(options);
    }
}
