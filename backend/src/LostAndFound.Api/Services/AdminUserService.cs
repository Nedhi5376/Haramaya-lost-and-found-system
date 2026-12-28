using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Admin;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Models;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

public class AdminUserService : IAdminUserService
{
    private readonly AppDbContext _db;

    public AdminUserService(AppDbContext db) => _db = db;

    public async Task<List<AdminUserDto>> GetAllUsersAsync()
    {
        return await _db.Users
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new AdminUserDto
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
                RoleId = u.RoleId,
                RoleName = u.Role.RoleName,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<AdminUserDto> UpdateUserAsync(int userId, UpdateAdminUserRequest request)
    {
        var user = await _db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user is null)
            throw new AppException("User not found.", StatusCodes.Status404NotFound);

        Role? newRole = null;
        if (request.RoleId.HasValue)
        {
            newRole = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == request.RoleId.Value);
            if (newRole is null)
                throw new AppException("Selected role does not exist.", StatusCodes.Status400BadRequest);
        }

        var targetRoleName = newRole?.RoleName ?? user.Role.RoleName;
        var targetIsActive = request.IsActive ?? user.IsActive;
        var wasActiveAdmin = user.IsActive && user.Role.RoleName == "System Administrator";
        var staysActiveAdmin = targetIsActive && targetRoleName == "System Administrator";

        if (wasActiveAdmin && !staysActiveAdmin)
        {
            var otherActiveAdminExists = await _db.Users.AnyAsync(u =>
                u.UserId != user.UserId &&
                u.IsActive &&
                u.Role.RoleName == "System Administrator");
            if (!otherActiveAdminExists)
                throw new AppException(
                    "At least one active System Administrator account must remain.",
                    StatusCodes.Status409Conflict);
        }

        if (newRole is not null)
        {
            user.RoleId = newRole.RoleId;
            user.Role = newRole;
        }

        if (request.IsActive.HasValue)
            user.IsActive = request.IsActive.Value;

        await _db.SaveChangesAsync();

        return new AdminUserDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            RoleId = user.RoleId,
            RoleName = user.Role.RoleName,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }
}
