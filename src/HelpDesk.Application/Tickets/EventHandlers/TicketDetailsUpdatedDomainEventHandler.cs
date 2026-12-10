using HelpDesk.Domain.Entities.Tickets.Events.TicketEvents;

namespace HelpDesk.Application.Tickets.EventHandlers;

public sealed class TicketDetailsUpdatedDomainEventHandler(IApplicationDbContext context)
    : INotificationHandler<DomainEventNotification<TicketDetailsUpdatedDomainEvent>>
{
    private readonly IApplicationDbContext _context = context;

    public Task Handle(
        DomainEventNotification<TicketDetailsUpdatedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        _context.TicketHistories.Add(
            TicketHistory.DetailsUpdated(domainEvent.TicketId, domainEvent.ActionByUserId));

        return Task.CompletedTask;
    }
}
