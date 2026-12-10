namespace HelpDesk.Application.Tickets.Commands.AssignTicket;

public sealed class AssignTicketCommandValidator : AbstractValidator<AssignTicketCommand>
{
    public AssignTicketCommandValidator()
    {
        RuleFor(x => x.TicketId)
            .GreaterThan(0);

        // A missing or zero userId used to travel all the way to the lookup and come back as a 404
        // for a user that was never named. It is a bad request.
        RuleFor(x => x.UserId)
            .GreaterThan(0)
            .WithMessage("A userId is required.");
    }
}
