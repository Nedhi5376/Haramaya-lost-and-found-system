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
    [Required]
    public int CategoryId { get; set; }

    /// <summary>Active campus location id.</summary>
    [Required]
    public int LocationId { get; set; }

    /// <summary>Date the item was lost ("YYYY-MM-DD"); cannot be in the future.</summary>
    [Required]
    public DateOnly DateLost { get; set; }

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
