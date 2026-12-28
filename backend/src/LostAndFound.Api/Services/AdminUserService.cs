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

    public async Task<List<AdminUserDto>> GetAllUsersAsync(string? search = null, int? roleId = null, bool? isActive = null)
    {
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term));
        }

        if (roleId.HasValue)
            query = query.Where(u => u.RoleId == roleId.Value);

        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);

        return await query
            .OrderByDescending(u => u.CreatedAt)
            .ThenByDescending(u => u.UserId)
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

    public async Task<List<RoleDto>> GetRolesAsync()
    {
        return await _db.Roles
            .AsNoTracking()
            .OrderBy(r => r.RoleId)
            .Select(r => new RoleDto
            {
                RoleId = r.RoleId,
                RoleName = r.RoleName
            })
            .ToListAsync();
    }

    public async Task<AdminUserDto> CreateUserAsync(CreateAdminUserRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            throw new AppException("Email is already registered.", StatusCodes.Status409Conflict);

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == request.RoleId);
        if (role is null)
            throw new AppException("Selected role does not exist.", StatusCodes.Status400BadRequest);

        var user = new User
        {
            RoleId = role.RoleId,
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = request.PhoneNumber.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
        {
            throw new AppException("Email is already registered.", StatusCodes.Status409Conflict);
        }

        return new AdminUserDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            RoleId = role.RoleId,
            RoleName = role.RoleName,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<AdminUserDto> UpdateUserAsync(int userId, UpdateAdminUserRequest request)
    {
        if (request.RoleId is null && !request.IsActive.HasValue)
            throw new AppException("Provide roleId, isActive, or both.", StatusCodes.Status400BadRequest);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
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
            await transaction.CommitAsync();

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
        catch (AppException)
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task ResetPasswordAsync(int userId, ResetUserPasswordRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user is null)
            throw new AppException("User not found.", StatusCodes.Status404NotFound);

        if (request.NewPassword.Length is < 8 or > 72)
            throw new AppException("New password must be between 8 and 72 characters.", StatusCodes.Status400BadRequest);

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await _db.SaveChangesAsync();
    }
}
