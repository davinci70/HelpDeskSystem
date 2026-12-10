namespace HelpDesk.Domain.Entities.Tickets.Events.TicketEvents;

public sealed record TicketCategoryChangedDomainEvent(
    int TicketId,
    int PreviousCategoryId,
    int CurrentCategoryId,
    int? ActionByUserId) : IDomainEvent
{
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
