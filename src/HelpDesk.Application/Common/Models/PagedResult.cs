using System;
using System.Collections.Generic;
using System.Text;

namespace HelpDesk.Application.Common.Models;

/// <summary>
/// One page of a list, with the counts a client needs to render paging controls.
/// </summary>
public sealed class PagedResult<T>
{
    /// <summary>The rows on this page.</summary>
    public IReadOnlyList<T> Items { get; init; } = [];

    /// <summary>The page that was returned, starting at 1.</summary>
    public int Page { get; init; }

    /// <summary>How many rows one page holds.</summary>
    public int PageSize { get; init; }

    /// <summary>How many rows match the filters in total, across every page.</summary>
    public int TotalCount { get; init; }

    /// <summary>How many pages the matching rows fill.</summary>
    public int TotalPages =>
        (int)Math.Ceiling(TotalCount / (double)PageSize);
}
