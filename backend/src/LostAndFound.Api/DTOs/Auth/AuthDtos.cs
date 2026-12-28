using System.ComponentModel.DataAnnotations;

namespace LostAndFound.Api.DTOs.Auth;

/// <summary>
/// US-01 registration request body.
/// </summary>
public class RegisterRequest
{
    /// <summary>Full display name; required, max 120 characters.</summary>
    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Unique email address; normalized to lowercase; max 150 characters.</summary>
    [Required, EmailAddress, MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Contact phone number; required, 7–25 characters (digits, optional +, spaces, hyphens, parentheses).</summary>
    [Required, MaxLength(25)]
    [RegularExpression(@"^\+?[0-9][0-9\s\-()]{5,23}$",
        ErrorMessage = "Phone number must be 7 to 25 valid characters.")]
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>Password; required, 8–72 characters (BCrypt maximum is 72 bytes).</summary>
    [Required, MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    [MaxLength(72, ErrorMessage = "Password cannot exceed 72 characters.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// US-02 login request body.
/// </summary>
public class LoginRequest
{
    [Required, EmailAddress, MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(72)]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Safe user summary returned by registration, login, and profile endpoints (never includes password hash).
/// </summary>
public class UserSummaryDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
}

/// <summary>
/// US-02 login response payload.
/// </summary>
public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserSummaryDto User { get; set; } = null!;
}

/// <summary>
/// Current authenticated user's profile (GET/PATCH /api/auth/me).
/// </summary>
public class UserProfileDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Partial profile update request for PATCH /api/auth/me; omitted fields stay unchanged.
/// </summary>
public class UpdateProfileRequest
{
    /// <summary>New full name (max 120 characters); omit to keep the current name.</summary>
    [MaxLength(120)]
    public string? FullName { get; set; }

    /// <summary>New phone number (7–25 valid characters); omit to keep the current phone.</summary>
    [MaxLength(25)]
    [RegularExpression(@"^\+?[0-9][0-9\s\-()]{5,23}$",
        ErrorMessage = "Phone number must be 7 to 25 valid characters.")]
    public string? PhoneNumber { get; set; }
}

/// <summary>
/// Change-password request for POST /api/auth/change-password.
/// </summary>
public class ChangePasswordRequest
{
    /// <summary>Current password for verification.</summary>
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    /// <summary>New password; 8–72 characters.</summary>
    [Required, MinLength(8, ErrorMessage = "New password must be at least 8 characters.")]
    [MaxLength(72, ErrorMessage = "New password cannot exceed 72 characters.")]
    public string NewPassword { get; set; } = string.Empty;
}
