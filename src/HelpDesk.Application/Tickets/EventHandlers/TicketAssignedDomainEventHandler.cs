using HelpDesk.Domain.Entities.Tickets.Events.TicketEvents;

namespace HelpDesk.Application.Tickets.EventHandlers;

public sealed class TicketAssignedDomainEventHandler(IApplicationDbContext context, INotificationService notificationService)
        : INotificationHandler<DomainEventNotification<TicketAssignedDomainEvent>>
{
    private readonly IApplicationDbContext _context = context;
    private readonly INotificationService _notificationService = notificationService;

    public async Task Handle(DomainEventNotification<TicketAssignedDomainEvent> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        // The history is read by people, so it carries the assignee's name rather than their id.
        var assigneeName = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == domainEvent.UserId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken);

        _context.TicketHistories.Add(
            TicketHistory.Assigned(
                domainEvent.TicketId,
                assigneeName ?? $"user #{domainEvent.UserId}",
                domainEvent.ActionByUserId));

        await _notificationService.SendToUserAsync(
            domainEvent.UserId,
            "Ticket Assigned",
            $"Ticket #{domainEvent.TicketId} has been assigned to you.",
            cancellationToken);
    }
}