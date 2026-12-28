namespace LostAndFound.Api.DTOs.Reference;

/// <summary>
/// Active item category option for report forms and search filters (all authenticated roles).
/// </summary>
public class CategoryOptionDto
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// Active campus location option for report forms and search filters (all authenticated roles).
/// </summary>
public class LocationOptionDto
{
    public int LocationId { get; set; }
    public string Name { get; set; } = string.Empty;
}
