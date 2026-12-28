using LostAndFound.Api.Data;
using LostAndFound.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Helpers;

/// <summary>
/// Shared validation for category/location ids used by lost-report and found-item writes.
/// </summary>
public static class ReferenceValidationHelper
{
    public static async Task<(ItemCategory Category, CampusLocation Location)> EnsureActiveReferencesAsync(
        AppDbContext db, int categoryId, int locationId)
    {
        var category = await db.ItemCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId);
        if (category is null)
            throw new AppException("Selected category does not exist or is inactive.", StatusCodes.Status404NotFound);
        if (!category.IsActive)
            throw new AppException("Selected category does not exist or is inactive.", StatusCodes.Status400BadRequest);

        var location = await db.CampusLocations
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.LocationId == locationId);
        if (location is null)
            throw new AppException("Selected location does not exist or is inactive.", StatusCodes.Status404NotFound);
        if (!location.IsActive)
            throw new AppException("Selected location does not exist or is inactive.", StatusCodes.Status400BadRequest);

        return (category, location);
    }
}
