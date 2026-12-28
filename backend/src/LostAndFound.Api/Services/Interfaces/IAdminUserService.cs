using LostAndFound.Api.DTOs.Admin;

namespace LostAndFound.Api.Services.Interfaces;

public interface IAdminUserService
{
    Task<List<AdminUserDto>> GetAllUsersAsync(string? search = null, int? roleId = null, bool? isActive = null);
    Task<List<RoleDto>> GetRolesAsync();
    Task<AdminUserDto> CreateUserAsync(CreateAdminUserRequest request);
    Task<AdminUserDto> UpdateUserAsync(int userId, UpdateAdminUserRequest request);
    Task ResetPasswordAsync(int userId, ResetUserPasswordRequest request);
}
