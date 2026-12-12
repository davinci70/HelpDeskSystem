using System;
using System.Collections.Generic;
using System.Text;

namespace HelpDesk.Domain.Enums;

/// <summary>
/// How urgent a ticket is. It travels as a number, and every schema in the API document lists the
/// names next to the values.
/// </summary>
public enum TicketPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}
