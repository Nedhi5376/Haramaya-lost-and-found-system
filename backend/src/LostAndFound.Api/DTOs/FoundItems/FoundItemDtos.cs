using System.ComponentModel.DataAnnotations;

namespace LostAndFound.Api.DTOs.FoundItems;

/// <summary>
/// US-06 query string filters for GET /api/found-items.
/// </summary>
public class FoundItemSearchQuery
{
    /// <summary>Optional case-insensitive text matched against title, public description, and reference code (max 100 characters).</summary>
    [MaxLength(100, ErrorMessage = "Keyword cannot exceed 100 characters.")]
    public string? Keyword { get; set; }

    /// <summary>Optional category filter.</summary>
    public int? CategoryId { get; set; }

    /// <summary>Optional campus location filter.</summary>
    public int? LocationId { get; set; }

    /// <summary>Optional inclusive earliest DateFound ("YYYY-MM-DD").</summary>
    public DateOnly? FromDate { get; set; }

    /// <summary>Optional inclusive latest DateFound ("YYYY-MM-DD"). Must be on or after fromDate.</summary>
    public DateOnly? ToDate { get; set; }

    /// <summary>Sort order: "newest" (default, DateFound desc), "oldest" (DateFound asc), "title" (title A–Z), or "reference" (reference code A–Z).</summary>
    public string? Sort { get; set; }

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
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string PublicDescription { get; set; } = string.Empty;
    public DateOnly DateFound { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Request body for PUT /api/found-items/{id} while a reporter's found item is still "Pending Verification".
/// </summary>
public class UpdateFoundItemRequest
{
    /// <summary>Active category id.</summary>
    [Required(ErrorMessage = "Category id is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Category id must be a positive number.")]
    public int CategoryId { get; set; }

    /// <summary>Active campus location id.</summary>
    [Required(ErrorMessage = "Location id is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Location id must be a positive number.")]
    public int LocationId { get; set; }

    /// <summary>Short item title; max 100 characters.</summary>
    [Required(ErrorMessage = "Title is required."), MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Public description; max 1000 characters.</summary>
    [Required(ErrorMessage = "Public description is required."), MaxLength(1000)]
    public string PublicDescription { get; set; } = string.Empty;

    /// <summary>Optional identifying details visible only to officers; max 1000 characters.</summary>
    [MaxLength(1000)]
    public string? PrivateDetails { get; set; }

    /// <summary>Date the item was found ("YYYY-MM-DD"); required and cannot be in the future.</summary>
    [Required(ErrorMessage = "Date found is required.")]
    public DateOnly? DateFound { get; set; }
}
