namespace HelpDesk.Domain.Entities.Tickets.Events.TicketEvents;

public sealed record TicketPriorityChangedDomainEvent(
    int TicketId,
    TicketPriority PreviousPriority,
    TicketPriority CurrentPriority,
    int? ActionByUserId) : IDomainEvent
{
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
