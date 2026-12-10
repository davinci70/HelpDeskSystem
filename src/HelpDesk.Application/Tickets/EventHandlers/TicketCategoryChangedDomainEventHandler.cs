using HelpDesk.Domain.Entities.Tickets.Events.TicketEvents;

namespace HelpDesk.Application.Tickets.EventHandlers;

public sealed class TicketCategoryChangedDomainEventHandler(IApplicationDbContext context)
    : INotificationHandler<DomainEventNotification<TicketCategoryChangedDomainEvent>>
{
    private readonly IApplicationDbContext _context = context;

    public async Task Handle(
        DomainEventNotification<TicketCategoryChangedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        // The history is read by people, so it carries the category names rather than their ids.
        var names = await _context.Categories
            .AsNoTracking()
            .Where(c => c.Id == domainEvent.PreviousCategoryId || c.Id == domainEvent.CurrentCategoryId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var previousName = names.TryGetValue(domainEvent.PreviousCategoryId, out var previous)
            ? previous
            : $"category #{domainEvent.PreviousCategoryId}";

        var currentName = names.TryGetValue(domainEvent.CurrentCategoryId, out var current)
            ? current
            : $"category #{domainEvent.CurrentCategoryId}";

        _context.TicketHistories.Add(
            TicketHistory.CategoryChanged(
                domainEvent.TicketId,
                previousName,
                currentName,
                domainEvent.ActionByUserId));
    }
}
