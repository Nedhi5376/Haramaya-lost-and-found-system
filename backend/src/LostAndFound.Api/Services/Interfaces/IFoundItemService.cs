using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.FoundItems;
using LostAndFound.Api.DTOs.Reporting;

namespace LostAndFound.Api.Services.Interfaces;

public interface IFoundItemService
{
    Task<PagedResult<PublicFoundItemDto>> SearchAvailableAsync(FoundItemSearchQuery query);
    Task<PublicFoundItemDto> GetAvailableByIdAsync(int foundItemId);
    Task<FoundItemResponseDto> UpdatePendingFoundItemAsync(int foundItemId, int userId, UpdateFoundItemRequest request);
    Task WithdrawPendingFoundItemAsync(int foundItemId, int userId);
}
