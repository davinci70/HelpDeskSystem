using System;
using System.Collections.Generic;
using System.Text;

namespace HelpDesk.Domain.Enums;

/// <summary>
/// Where a ticket sits in its workflow. It moves Open to InProgress to Resolved to Closed, and back
/// to Open when it is reopened.
/// </summary>
public enum TicketStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4
}
