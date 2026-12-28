using System.Text.RegularExpressions;
using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Auth;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Models;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

public class AuthService : IAuthService
{
    private static readonly Regex PhoneRegex = new(@"^\+?[0-9][0-9\s\-()]{5,23}$", RegexOptions.Compiled);

    private readonly AppDbContext _db;
    private readonly JwtTokenHelper _jwt;

    public AuthService(AppDbContext db, JwtTokenHelper jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<UserSummaryDto> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            throw new AppException("Email is already registered.", StatusCodes.Status409Conflict);

        var campusRole = await _db.Roles.FirstAsync(r => r.RoleName == "Campus User");

        var user = new User
        {
            RoleId = campusRole.RoleId,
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

        return new UserSummaryDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            RoleName = campusRole.RoleName
        };
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == email);

        if (user is null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new AppException("Invalid email or password.", StatusCodes.Status401Unauthorized);

        var (token, expiresAt) = _jwt.GenerateToken(user, user.Role.RoleName);

        return new LoginResponseDto
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = new UserSummaryDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                RoleName = user.Role.RoleName
            }
        };
    }

    public async Task<UserProfileDto> GetProfileAsync(int userId)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);

        if (user is null)
            throw new AppException("Account is inactive or no longer exists.", StatusCodes.Status401Unauthorized);

        return MapProfile(user);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(int userId, UpdateProfileRequest request)
    {
        if (request.FullName is null && request.PhoneNumber is null)
            throw new AppException("Provide at least one field to update.", StatusCodes.Status400BadRequest);

        var user = await _db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);

        if (user is null)
            throw new AppException("Account is inactive or no longer exists.", StatusCodes.Status401Unauthorized);

        if (request.FullName is not null)
        {
            var fullName = request.FullName.Trim();
            if (string.IsNullOrWhiteSpace(fullName))
                throw new AppException("Full name cannot be blank.", StatusCodes.Status400BadRequest);
            if (fullName.Length > 120)
                throw new AppException("Full name cannot exceed 120 characters.", StatusCodes.Status400BadRequest);
            user.FullName = fullName;
        }

        if (request.PhoneNumber is not null)
        {
            var phone = request.PhoneNumber.Trim();
            if (!PhoneRegex.IsMatch(phone))
                throw new AppException("Phone number must be 7 to 25 valid characters.", StatusCodes.Status400BadRequest);
            user.PhoneNumber = phone;
        }

        await _db.SaveChangesAsync();
        return MapProfile(user);
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);
        if (user is null)
            throw new AppException("Account is inactive or no longer exists.", StatusCodes.Status401Unauthorized);

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new AppException("Current password is incorrect.", StatusCodes.Status400BadRequest);

        if (request.NewPassword.Length is < 8 or > 72)
            throw new AppException("New password must be between 8 and 72 characters.", StatusCodes.Status400BadRequest);

        if (request.NewPassword == request.CurrentPassword)
            throw new AppException("New password must be different from the current password.", StatusCodes.Status400BadRequest);

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await _db.SaveChangesAsync();
    }

    private static UserProfileDto MapProfile(User user) => new()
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
