using LostAndFound.Api.DTOs.Auth;

namespace LostAndFound.Api.Services.Interfaces;

public interface IAuthService
{
    Task<UserSummaryDto> RegisterAsync(RegisterRequest request);
    Task<LoginResponseDto> LoginAsync(LoginRequest request);
    Task<UserProfileDto> GetProfileAsync(int userId);
    Task<UserProfileDto> UpdateProfileAsync(int userId, UpdateProfileRequest request);
    Task ChangePasswordAsync(int userId, ChangePasswordRequest request);
}
