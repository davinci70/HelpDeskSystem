using HelpDesk.Domain.Entities.Tickets.Events.TicketEvents;

namespace HelpDesk.Application.Tickets.EventHandlers;

public sealed class TicketPriorityChangedDomainEventHandler(IApplicationDbContext context)
    : INotificationHandler<DomainEventNotification<TicketPriorityChangedDomainEvent>>
{
    private readonly IApplicationDbContext _context = context;

    public Task Handle(
        DomainEventNotification<TicketPriorityChangedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        _context.TicketHistories.Add(
            TicketHistory.PriorityChanged(
                domainEvent.TicketId,
                domainEvent.PreviousPriority,
                domainEvent.CurrentPriority,
                domainEvent.ActionByUserId));

        return Task.CompletedTask;
    }
}
