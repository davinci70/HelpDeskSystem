namespace HelpDesk.Domain.Entities.Tickets;

public sealed class TicketHistory : Entity
{
    private TicketHistory()
    {
    }

    private TicketHistory(
        int ticketId,
        TicketHistoryType type,
        string description,
        int? actionByUserId,
        int? ticketCommentId = null)
    {
        if (ticketId <= 0)
        {
            throw new ArgumentException(
                "Ticket ID must be greater than zero.",
                nameof(ticketId));
        }

        if (actionByUserId.HasValue && actionByUserId.Value <= 0)
        {
            throw new ArgumentException(
                "Action by user ID must be greater than zero.",
                nameof(actionByUserId));
        }

        if (ticketCommentId.HasValue && ticketCommentId.Value <= 0)
        {
            throw new ArgumentException(
                "Ticket comment ID must be greater than zero.",
                nameof(ticketCommentId));
        }

        TicketId = ticketId;
        Type = type;
        Description = description;
        ActionByUserId = actionByUserId;
        TicketCommentId = ticketCommentId;
        CreatedAt = DateTime.UtcNow;
    }

    public int TicketId { get; private set; }

    public TicketHistoryType Type { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public int? ActionByUserId { get; private set; }

    public int? TicketCommentId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public Ticket Ticket { get; private set; } = null!;

    public static TicketHistory Created(
        int ticketId,
        int? actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.Created,
            "Ticket created.",
            actionByUserId);
    }

    public static TicketHistory Assigned(
        int ticketId,
        string assigneeName,
        int? actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.Assigned,
            $"Assigned to {assigneeName}.",
            actionByUserId);
    }

    public static TicketHistory DetailsUpdated(
        int ticketId,
        int? actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.DetailsUpdated,
            "Title or description updated.",
            actionByUserId);
    }

    public static TicketHistory PriorityChanged(
        int ticketId,
        TicketPriority previousPriority,
        TicketPriority currentPriority,
        int? actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.PriorityChanged,
            $"Priority changed from {previousPriority} to {currentPriority}.",
            actionByUserId);
    }

    public static TicketHistory CategoryChanged(
        int ticketId,
        string previousCategoryName,
        string currentCategoryName,
        int? actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.CategoryChanged,
            $"Category changed from {previousCategoryName} to {currentCategoryName}.",
            actionByUserId);
    }

    public static TicketHistory Started(
        int ticketId,
        int? actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.Started,
            "Work started.",
            actionByUserId);
    }

    public static TicketHistory Resolved(
        int ticketId,
        int? actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.Resolved,
            "Ticket resolved.",
            actionByUserId);
    }

    public static TicketHistory Closed(
        int ticketId,
        int? actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.Closed,
            "Ticket closed.",
            actionByUserId);
    }

    public static TicketHistory Reopened(
        int ticketId,
        int? actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.Reopened,
            "Ticket reopened.",
            actionByUserId);
    }

    public static TicketHistory CommentAdded(
        int ticketId,
        int commentId,
        int actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.CommentAdded,
            "Comment added.",
            actionByUserId,
            commentId);
    }

    public static TicketHistory CommentUpdated(
        int ticketId,
        int commentId,
        int actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.CommentUpdated,
            "Comment updated.",
            actionByUserId,
            commentId);
    }

    public static TicketHistory CommentDeleted(
        int ticketId,
        int commentId,
        int actionByUserId)
    {
        return new TicketHistory(
            ticketId,
            TicketHistoryType.CommentDeleted,
            "Comment deleted.",
            actionByUserId,
            commentId);
    }
}