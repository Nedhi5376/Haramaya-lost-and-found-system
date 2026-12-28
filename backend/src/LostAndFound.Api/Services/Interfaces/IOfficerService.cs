using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.Officer;

namespace LostAndFound.Api.Services.Interfaces;

public interface IOfficerService
{
    Task<List<PendingFoundItemDto>> GetPendingFoundItemsAsync();
    Task<PagedResult<OfficerFoundItemDto>> GetFoundItemsAsync(string? status, string? keyword, int page, int pageSize);
    Task<OfficerFoundItemDto> GetFoundItemByIdAsync(int foundItemId);
    Task<VerifyFoundItemResponseDto> VerifyFoundItemAsync(int foundItemId, int officerUserId, VerifyFoundItemRequest request);
    Task<RejectFoundItemResponseDto> RejectFoundItemAsync(int foundItemId, int officerUserId, RejectFoundItemRequest request);

    Task<List<SuggestedMatchDto>> GetSuggestedMatchesAsync(int foundItemId);
    Task<MatchResponseDto> ConfirmMatchAsync(int officerUserId, ConfirmMatchRequest request);
    Task<PagedResult<MatchDetailDto>> GetMatchesAsync(int page, int pageSize);
    Task<MatchDetailDto> GetMatchByIdAsync(int matchId);

    Task<List<PendingClaimReviewDto>> GetPendingClaimsAsync();
    Task<List<ApprovedClaimDto>> GetApprovedClaimsAsync(bool readyOnly);
    Task<ApproveClaimResponseDto> ApproveClaimAsync(int claimId, int officerUserId);
    Task<RejectClaimResponseDto> RejectClaimAsync(int claimId, int officerUserId, RejectClaimRequest request);

    Task<HandoverResponseDto> RecordHandoverAsync(int officerUserId, RecordHandoverRequest request);
    Task<PagedResult<HandoverResponseDto>> GetHandoversAsync(int page, int pageSize);
    Task<HandoverResponseDto> GetHandoverByIdAsync(int handoverId);
}
