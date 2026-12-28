using System.ComponentModel.DataAnnotations;

namespace LostAndFound.Api.DTOs.Admin;

/// <summary>
/// US-13 admin user list/update response row. Never includes password hashes.
/// </summary>
public class AdminUserDto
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
/// US-13 admin user update request; both fields are optional.
/// </summary>
public class UpdateAdminUserRequest
{
    /// <summary>New role id; omit to keep the current role.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Role id must be a positive number.")]
    public int? RoleId { get; set; }

    /// <summary>New active flag; omit to keep the current value.</summary>
    public bool? IsActive { get; set; }
}

/// <summary>
/// US-13 admin create-user request body.
/// </summary>
public class CreateAdminUserRequest
{
    /// <summary>Full display name; required, max 120 characters.</summary>
    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Unique email address; normalized to lowercase; max 150 characters.</summary>
    [Required, EmailAddress, MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Contact phone number; 7–25 valid characters.</summary>
    [Required, MaxLength(25)]
    [RegularExpression(@"^\+?[0-9][0-9\s\-()]{5,23}$",
        ErrorMessage = "Phone number must be 7 to 25 valid characters.")]
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>Initial password; 8–72 characters.</summary>
    [Required, MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    [MaxLength(72, ErrorMessage = "Password cannot exceed 72 characters.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Role id from GET /api/admin/roles (for example 2 = Lost &amp; Found Officer).</summary>
    [Required(ErrorMessage = "Role id is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Role id must be a positive number.")]
    public int RoleId { get; set; }
}

/// <summary>
/// US-13 admin password-reset request body.
/// </summary>
public class ResetUserPasswordRequest
{
    /// <summary>New temporary password; 8–72 characters.</summary>
    [Required, MinLength(8, ErrorMessage = "New password must be at least 8 characters.")]
    [MaxLength(72, ErrorMessage = "New password cannot exceed 72 characters.")]
    public string NewPassword { get; set; } = string.Empty;
}

/// <summary>
/// System role row (GET /api/admin/roles).
/// </summary>
public class RoleDto
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
}
