namespace LostAndFound.Api.DTOs.Common;

/// <summary>
/// Standard pagination wrapper used by list endpoints.
/// </summary>
public class PagedResult<T>
{
    /// <summary>Items on the current page.</summary>
    public List<T> Items { get; set; } = new();

    /// <summary>Total number of matching records across all pages.</summary>
    public int TotalCount { get; set; }

    /// <summary>Current 1-based page number.</summary>
    public int Page { get; set; }

    /// <summary>Effective page size used for this response.</summary>
    public int PageSize { get; set; }
}
