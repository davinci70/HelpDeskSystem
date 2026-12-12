namespace HelpDesk.Application.Common.Models;

/// <summary>
/// The field <c>GET /api/Tickets</c> sorts by.
/// </summary>
public enum TicketSortField
{
    CreatedAt = 0,
    Title = 1,
    Priority = 2,
    Status = 3
}
