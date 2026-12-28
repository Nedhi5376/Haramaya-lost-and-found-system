using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace LostAndFound.Api.DTOs.Reporting;

/// <summary>
/// US-03 multipart/form-data request for POST /api/lost-reports.
/// </summary>
public class CreateLostReportRequest
{
    /// <summary>Active category id from GET /api/reference/categories (or GET /api/admin/categories).</summary>
    [Required(ErrorMessage = "Category id is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Category id must be a positive number.")]
    public int CategoryId { get; set; }

    /// <summary>Active campus location id from GET /api/reference/locations.</summary>
    [Required(ErrorMessage = "Location id is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Location id must be a positive number.")]
    public int LocationId { get; set; }

    /// <summary>Short item title; max 100 characters.</summary>
    [Required(ErrorMessage = "Title is required."), MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Public description; max 1000 characters.</summary>
    [Required(ErrorMessage = "Description is required."), MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Date the item was lost ("YYYY-MM-DD"); required and cannot be in the future.</summary>
    [Required(ErrorMessage = "Date lost is required.")]
    public DateOnly? DateLost { get; set; }

    /// <summary>Optional photo: image/jpeg or image/png, maximum 2 MB (2097152 bytes). File signature is validated server-side.</summary>
    public IFormFile? Photo { get; set; }
}

/// <summary>
/// US-03 response payload.
/// </summary>
public class LostReportResponseDto
{
    public int LostReportId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public int LocationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly DateLost { get; set; }
    /// <summary>Relative URL under /uploads/lost-photos/, or null when no photo was uploaded.</summary>
    public string? PhotoUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// US-04 JSON request for POST /api/found-items.
/// </summary>
public class CreateFoundItemRequest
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

    /// <summary>Public description shown after verification; max 1000 characters.</summary>
    [Required(ErrorMessage = "Public description is required."), MaxLength(1000)]
    public string PublicDescription { get; set; } = string.Empty;

    /// <summary>Optional identifying details visible only to officers; max 1000 characters.</summary>
    [MaxLength(1000)]
    public string? PrivateDetails { get; set; }

    /// <summary>Date the item was found ("YYYY-MM-DD"); required and cannot be in the future.</summary>
    [Required(ErrorMessage = "Date found is required.")]
    public DateOnly? DateFound { get; set; }
}

/// <summary>
/// US-04 response payload. privateDetails is intentionally not returned.
/// </summary>
public class FoundItemResponseDto
{
    public int FoundItemId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string PublicDescription { get; set; } = string.Empty;
    public DateOnly DateFound { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
