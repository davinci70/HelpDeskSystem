namespace HelpDesk.Domain.Enums;

/// <summary>
/// The step a history row records, from the ticket being opened to a comment being deleted.
/// </summary>
public enum TicketHistoryType
{
    Created = 1,

    Assigned = 2,

    Started = 3,

    Resolved = 4,

    Closed = 5,

    Reopened = 6,

    CommentAdded = 7,

    CommentUpdated = 8,

    CommentDeleted = 9,

    PriorityChanged = 10,

    CategoryChanged = 11,

    DetailsUpdated = 12
}
