using LostAndFound.Api.DTOs.Common;

namespace LostAndFound.Api.Helpers;

/// <summary>
/// Normalizes page/pageSize query values and builds consistent <see cref="PagedResult{T}"/> responses.
/// </summary>
public static class PaginationHelper
{
    public const int DefaultPageSize = 12;
    public const int MaxPageSize = 100;

    /// <summary>
    /// Clamps page to at least 1 and pageSize to the 1–100 range (default 12 when below 1).
    /// </summary>
    public static (int Page, int PageSize) Normalize(int page, int pageSize, int defaultPageSize = DefaultPageSize)
    {
        var safeDefault = defaultPageSize is < 1 or > MaxPageSize ? DefaultPageSize : defaultPageSize;
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize < 1 ? safeDefault : Math.Min(pageSize, MaxPageSize);
        return (safePage, safePageSize);
    }

    /// <summary>
    /// Computes the safe Skip count; returns null when the requested page starts beyond the result set.
    /// Avoids integer overflow for very large page values.
    /// </summary>
    public static int? GetSkip(int page, int pageSize, int totalCount)
    {
        var skip = (long)(page - 1) * pageSize;
        if (skip >= totalCount || skip > int.MaxValue)
            return null;
        return (int)skip;
    }

    public static PagedResult<T> Create<T>(List<T> items, int totalCount, int page, int pageSize) => new()
    {
        Items = items,
        TotalCount = totalCount,
        Page = page,
        PageSize = pageSize
    };
}
