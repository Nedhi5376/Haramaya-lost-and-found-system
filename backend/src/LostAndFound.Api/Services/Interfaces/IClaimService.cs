using LostAndFound.Api.DTOs.Claims;

namespace LostAndFound.Api.Services.Interfaces;

public interface IClaimService
{
    Task<ClaimSubmittedResponseDto> SubmitClaimAsync(int userId, CreateClaimRequest request);
    Task<WithdrawnClaimResponseDto> WithdrawClaimAsync(int claimId, int userId);
}
