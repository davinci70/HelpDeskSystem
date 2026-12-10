using FluentAssertions;
using HelpDesk.Application.Tickets.Commands.AssignTicket;

namespace HelpDesk.Application.Tests.Tickets.Commands.AssignTicket;

public sealed class AssignTicketCommandValidatorTests
{
    private readonly AssignTicketCommandValidator _validator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ShouldReject_WhenTheUserIdIsMissing(int userId)
    {
        var result = await _validator.ValidateAsync(new AssignTicketCommand(TicketId: 1, UserId: userId));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(AssignTicketCommand.UserId));
    }

    [Fact]
    public async Task ShouldReject_WhenTheTicketIdIsMissing()
    {
        var result = await _validator.ValidateAsync(new AssignTicketCommand(TicketId: 0, UserId: 2));

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ShouldAccept_ARealTicketAndUser()
    {
        var result = await _validator.ValidateAsync(new AssignTicketCommand(TicketId: 1, UserId: 2));

        result.IsValid.Should().BeTrue();
    }
}
