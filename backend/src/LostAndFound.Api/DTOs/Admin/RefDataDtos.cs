using System.ComponentModel.DataAnnotations;

namespace LostAndFound.Api.DTOs.Admin;

/// <summary>
/// US-13 item category row.
/// </summary>
public class CategoryDto
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// US-13 create category request body.
/// </summary>
public class CreateCategoryRequest
{
    /// <summary>Unique category name (case-insensitive); required, max 100 characters.</summary>
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(100, ErrorMessage = "Name cannot exceed 100 characters.")]
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// US-13 update category request body.
/// </summary>
public class UpdateCategoryRequest
{
    /// <summary>Unique category name (case-insensitive); required, max 100 characters.</summary>
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(100, ErrorMessage = "Name cannot exceed 100 characters.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional active flag; omit to keep the current value.</summary>
    public bool? IsActive { get; set; }
}

/// <summary>
/// US-13 campus location row.
/// </summary>
public class LocationDto
{
    public int LocationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// US-13 create campus location request body.
/// </summary>
public class CreateLocationRequest
{
    /// <summary>Unique location name (case-insensitive); required, max 120 characters.</summary>
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(120, ErrorMessage = "Name cannot exceed 120 characters.")]
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// US-13 update campus location request body.
/// </summary>
public class UpdateLocationRequest
{
    /// <summary>Unique location name (case-insensitive); required, max 120 characters.</summary>
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(120, ErrorMessage = "Name cannot exceed 120 characters.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional active flag; omit to keep the current value.</summary>
    public bool? IsActive { get; set; }
}
