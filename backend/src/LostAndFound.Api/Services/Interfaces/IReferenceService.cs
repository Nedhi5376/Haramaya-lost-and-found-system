using LostAndFound.Api.DTOs.Reference;

namespace LostAndFound.Api.Services.Interfaces;

public interface IReferenceService
{
    Task<List<CategoryOptionDto>> GetActiveCategoriesAsync();
    Task<List<LocationOptionDto>> GetActiveLocationsAsync();
}
