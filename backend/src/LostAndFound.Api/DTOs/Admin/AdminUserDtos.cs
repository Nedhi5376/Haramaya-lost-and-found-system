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
    public int? RoleId { get; set; }

    /// <summary>New active flag; omit to keep the current value.</summary>
    public bool? IsActive { get; set; }
}
