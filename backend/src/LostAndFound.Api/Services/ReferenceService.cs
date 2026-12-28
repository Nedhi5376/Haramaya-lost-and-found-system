using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Reference;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

public class ReferenceService : IReferenceService
{
    private readonly AppDbContext _db;

    public ReferenceService(AppDbContext db) => _db = db;

    public async Task<List<CategoryOptionDto>> GetActiveCategoriesAsync()
    {
        return await _db.ItemCategories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.CategoryName)
            .Select(c => new CategoryOptionDto
            {
                CategoryId = c.CategoryId,
                Name = c.CategoryName
            })
            .ToListAsync();
    }

    public async Task<List<LocationOptionDto>> GetActiveLocationsAsync()
    {
        return await _db.CampusLocations
            .AsNoTracking()
            .Where(l => l.IsActive)
            .OrderBy(l => l.LocationName)
            .Select(l => new LocationOptionDto
            {
                LocationId = l.LocationId,
                Name = l.LocationName
            })
            .ToListAsync();
    }
}
