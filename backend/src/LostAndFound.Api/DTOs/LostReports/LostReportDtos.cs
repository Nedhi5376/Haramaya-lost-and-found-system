using System.ComponentModel.DataAnnotations;

namespace LostAndFound.Api.DTOs.LostReports;

/// <summary>
/// US-05 request body for PUT /api/lost-reports/{id}.
/// </summary>
public class UpdateLostReportRequest
{
    /// <summary>Short item title; max 100 characters.</summary>
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(100, ErrorMessage = "Title cannot exceed 100 characters.")]
    public string Title { get; set; } = string.Empty;

    /// <summary>Active category id.</summary>
    [Required(ErrorMessage = "Category id is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Category id must be a positive number.")]
    public int CategoryId { get; set; }

    /// <summary>Active campus location id.</summary>
    [Required(ErrorMessage = "Location id is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Location id must be a positive number.")]
    public int LocationId { get; set; }

    /// <summary>Date the item was lost ("YYYY-MM-DD"); required and cannot be in the future.</summary>
    [Required(ErrorMessage = "Date lost is required.")]
    public DateOnly? DateLost { get; set; }

    /// <summary>Public description; max 1000 characters.</summary>
    [Required(ErrorMessage = "Description is required.")]
    [MaxLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// US-05 response payload for an updated lost report.
/// </summary>
public class UpdatedLostReportResponseDto
{
    public int LostReportId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public int LocationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly DateLost { get; set; }
    public string? PhotoUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// US-05 response payload for a cancelled lost report.
/// </summary>
public class CancelLostReportResponseDto
{
    public int LostReportId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Full lost report view for GET /api/lost-reports and GET /api/lost-reports/{id} (owner only).
/// Includes category/location names and match linkage for the report detail/edit screen.
/// </summary>
public class LostReportDetailDto
{
    public int LostReportId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly DateLost { get; set; }
    /// <summary>Relative URL under /uploads/lost-photos/, or null when no photo was uploaded.</summary>
    public string? PhotoUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    /// <summary>Match id when the report has been matched by an officer; otherwise null.</summary>
    public int? MatchId { get; set; }
    /// <summary>Id of the matched found item, if any.</summary>
    public int? MatchedFoundItemId { get; set; }
    /// <summary>Reference code of the matched found item, if any.</summary>
    public string? MatchedFoundItemReferenceCode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
