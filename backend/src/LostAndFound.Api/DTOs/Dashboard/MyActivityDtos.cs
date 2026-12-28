namespace LostAndFound.Api.DTOs.Dashboard;

/// <summary>
/// US-12 dashboard lost-report row (caller's own reports only).
/// </summary>
public class MyLostReportDto
{
    public int LostReportId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public DateOnly DateLost { get; set; }
    /// <summary>Relative photo URL under /uploads/lost-photos/, or null when no photo was uploaded.</summary>
    public string? PhotoUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsMatched { get; set; }
    /// <summary>Human-readable match/resolution notice; null when the report is not matched or is cancelled.</summary>
    public string? MatchNotice { get; set; }
    public int? MatchId { get; set; }
    public int? MatchedFoundItemId { get; set; }
    public string? MatchedFoundItemReferenceCode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// US-12 dashboard found-report row (caller's own submissions only). Never includes privateDetails.
/// </summary>
public class MyFoundReportDto
{
    public int FoundItemId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string PublicDescription { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public DateOnly DateFound { get; set; }
    public string Status { get; set; } = string.Empty;
    /// <summary>Rejection note shown to the reporter when Status is "Rejected"; otherwise null.</summary>
    public string? RejectionNote { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// US-12 dashboard claim row (caller's own claims only).
/// </summary>
public class MyClaimDto
{
    public int ClaimId { get; set; }
    public int FoundItemId { get; set; }
    public string FoundItemReferenceCode { get; set; } = string.Empty;
    public string FoundItemTitle { get; set; } = string.Empty;
    public string FoundItemCategoryName { get; set; } = string.Empty;
    public string FoundItemLocationName { get; set; } = string.Empty;
    public DateOnly FoundItemDateFound { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    /// <summary>Storage bin shown only while an Approved claim has not yet been handed over.</summary>
    public string? StorageBinCode { get; set; }
    /// <summary>Pickup instructions shown only while an Approved claim has not yet been handed over.</summary>
    public string? PickupInstructions { get; set; }
    public string? RejectionReason { get; set; }
    /// <summary>True once the officer recorded a handover for this Approved claim.</summary>
    public bool IsHandedOver { get; set; }
    public int? HandoverId { get; set; }
    public DateTime? HandedOverAt { get; set; }
}

/// <summary>
/// US-12 three-tab personal activity response.
/// </summary>
public class MyActivityResponseDto
{
    public List<MyLostReportDto> LostReports { get; set; } = new();
    public List<MyFoundReportDto> FoundReports { get; set; } = new();
    public List<MyClaimDto> Claims { get; set; } = new();
}
