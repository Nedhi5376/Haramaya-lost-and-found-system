using System.ComponentModel.DataAnnotations;

namespace LostAndFound.Api.DTOs.Officer;

/// <summary>
/// US-08 suggested match candidate (an Open lost report ranked against a found item).
/// </summary>
public class SuggestedMatchDto
{
    public int LostReportId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public DateOnly DateLost { get; set; }
    public string Status { get; set; } = string.Empty;
    /// <summary>Always true (candidates are filtered to the found item's category).</summary>
    public bool CategoryMatches { get; set; }
    /// <summary>True when the lost report and found item share the same location.</summary>
    public bool LocationMatches { get; set; }
    /// <summary>Absolute difference in days between DateLost and DateFound.</summary>
    public int DateDifferenceDays { get; set; }
    /// <summary>Score: 50 for same category + 30 for same location + max(0, 20 - days apart).</summary>
    public int MatchScore { get; set; }
}

/// <summary>
/// US-08 confirm match request body.
/// </summary>
public class ConfirmMatchRequest
{
    /// <summary>Open lost report to match (must be greater than 0).</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Lost report id must be a positive number.")]
    public int LostReportId { get; set; }

    /// <summary>Available found item to match (must be greater than 0).</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Found item id must be a positive number.")]
    public int FoundItemId { get; set; }
}

/// <summary>
/// US-08 confirm match response payload.
/// </summary>
public class MatchResponseDto
{
    public int MatchId { get; set; }
    public int LostReportId { get; set; }
    public int FoundItemId { get; set; }
    public string LostReportStatus { get; set; } = string.Empty;
    public DateTime MatchedAt { get; set; }
}

/// <summary>
/// Officer match record row for GET /api/officer/matches and GET /api/officer/matches/{id}.
/// </summary>
public class MatchDetailDto
{
    public int MatchId { get; set; }
    public int LostReportId { get; set; }
    public string LostReportReferenceCode { get; set; } = string.Empty;
    public string LostReportTitle { get; set; } = string.Empty;
    public string LostReportStatus { get; set; } = string.Empty;
    public int FoundItemId { get; set; }
    public string FoundItemReferenceCode { get; set; } = string.Empty;
    public string FoundItemTitle { get; set; } = string.Empty;
    public string FoundItemStatus { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public int MatchedByUserId { get; set; }
    public string MatchedByName { get; set; } = string.Empty;
    public DateTime MatchedAt { get; set; }
}

/// <summary>
/// US-10 pending claim review row (officer only; includes privateDetails and storage bin).
/// </summary>
public class PendingClaimReviewDto
{
    public int ClaimId { get; set; }
    public int FoundItemId { get; set; }
    public string FoundItemReferenceCode { get; set; } = string.Empty;
    public string FoundItemTitle { get; set; } = string.Empty;
    public string PublicDescription { get; set; } = string.Empty;
    public string? PrivateDetails { get; set; }
    public string? StorageBinCode { get; set; }
    public int ClaimantUserId { get; set; }
    public string ClaimantName { get; set; } = string.Empty;
    public string ClaimantEmail { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string ProofDescription { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
}

/// <summary>
/// US-10/11 approved claim row for GET /api/officer/claims/approved (ready-for-handover queue and audit).
/// </summary>
public class ApprovedClaimDto
{
    public int ClaimId { get; set; }
    public int FoundItemId { get; set; }
    public string FoundItemReferenceCode { get; set; } = string.Empty;
    public string FoundItemTitle { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string? StorageBinCode { get; set; }
    public int ClaimantUserId { get; set; }
    public string ClaimantName { get; set; } = string.Empty;
    public string ClaimantEmail { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string ProofDescription { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    /// <summary>True once a handover has been recorded for this claim.</summary>
    public bool IsHandedOver { get; set; }
    public int? HandoverId { get; set; }
    public DateTime? HandedOverAt { get; set; }
}

/// <summary>
/// US-10 approve claim response payload.
/// </summary>
public class ApproveClaimResponseDto
{
    public int ClaimId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ItemStatus { get; set; } = string.Empty;
    public int AutoRejectedCount { get; set; }
    public DateTime ReviewedAt { get; set; }
}

/// <summary>
/// US-10 reject claim request body.
/// </summary>
public class RejectClaimRequest
{
    /// <summary>Reason for rejecting the claim; required, max 500 characters.</summary>
    public string? RejectionReason { get; set; }
}

/// <summary>
/// US-10 reject claim response payload.
/// </summary>
public class RejectClaimResponseDto
{
    public int ClaimId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string RejectionReason { get; set; } = string.Empty;
    public DateTime ReviewedAt { get; set; }
}

/// <summary>
/// US-11 record handover request body.
/// </summary>
public class RecordHandoverRequest
{
    /// <summary>Approved claim being handed over (must be greater than 0).</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Claim id must be a positive number.")]
    public int ClaimId { get; set; }

    /// <summary>Claimant ID document type (e.g. "Campus ID"); required, max 50 characters.</summary>
    public string? IdDocumentType { get; set; }

    /// <summary>Claimant ID document number; required, max 60 characters. Stored server-side; responses return only a masked value.</summary>
    public string? IdDocumentNumber { get; set; }

    /// <summary>Optional handover notes; max 500 characters.</summary>
    public string? Notes { get; set; }
}

/// <summary>
/// US-11 handover receipt payload returned by POST /api/officer/handovers and GET /api/officer/handovers.
/// The ID document number is always masked in responses (PII protection).
/// </summary>
public class HandoverResponseDto
{
    public int HandoverId { get; set; }
    public int ClaimId { get; set; }
    public string ClaimStatus { get; set; } = string.Empty;
    public int FoundItemId { get; set; }
    public string FoundItemReferenceCode { get; set; } = string.Empty;
    public string FoundItemTitle { get; set; } = string.Empty;
    public string ItemStatus { get; set; } = string.Empty;
    public int ClaimantUserId { get; set; }
    public string ClaimantName { get; set; } = string.Empty;
    public string ClaimantEmail { get; set; } = string.Empty;
    public string? IdDocumentType { get; set; }
    /// <summary>Masked document number, showing only the last 4 characters (for example "****6789").</summary>
    public string? IdDocumentNumberMasked { get; set; }
    public string? Notes { get; set; }
    public int HandedByUserId { get; set; }
    public string HandedByName { get; set; } = string.Empty;
    public int? LostReportId { get; set; }
    public string? LostReportReferenceCode { get; set; }
    /// <summary>Status of the linked lost report after handover ("Resolved"), or null when no lost report is linked.</summary>
    public string? LostReportStatus { get; set; }
    public DateTime HandedOverAt { get; set; }
}
