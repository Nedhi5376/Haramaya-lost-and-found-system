namespace LostAndFound.Api.DTOs.FoundItems;

/// <summary>
/// US-06 query string filters for GET /api/found-items.
/// </summary>
public class FoundItemSearchQuery
{
    /// <summary>Optional case-insensitive text matched against title, public description, and reference code.</summary>
    public string? Keyword { get; set; }

    /// <summary>Optional category filter.</summary>
    public int? CategoryId { get; set; }

    /// <summary>Optional campus location filter.</summary>
    public int? LocationId { get; set; }

    /// <summary>Optional inclusive earliest DateFound ("YYYY-MM-DD").</summary>
    public DateOnly? FromDate { get; set; }

    /// <summary>Optional inclusive latest DateFound ("YYYY-MM-DD"). Must be on or after fromDate.</summary>
    public DateOnly? ToDate { get; set; }

    /// <summary>1-based page number. Defaults to 1; values below 1 are clamped to 1.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Items per page. Defaults to 12; values below 1 become 12 and values above 100 are capped at 100.</summary>
    public int PageSize { get; set; } = 12;
}

/// <summary>
/// Public (campus-safe) view of an Available found item. Never includes privateDetails.
/// </summary>
public class PublicFoundItemDto
{
    public int FoundItemId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string PublicDescription { get; set; } = string.Empty;
    public DateOnly DateFound { get; set; }
    public string Status { get; set; } = string.Empty;
}
