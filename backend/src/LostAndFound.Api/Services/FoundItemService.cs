using System.Linq.Expressions;
using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.FoundItems;
using LostAndFound.Api.DTOs.Reporting;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Models;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

public class FoundItemService : IFoundItemService
{
    private static readonly Expression<Func<FoundItem, PublicFoundItemDto>> PublicProjection = fi => new()
    {
        FoundItemId = fi.FoundItemId,
        ReferenceCode = fi.ReferenceCode,
        Title = fi.Title,
        CategoryId = fi.CategoryId,
        CategoryName = fi.Category.CategoryName,
        LocationId = fi.LocationId,
        LocationName = fi.Location.LocationName,
        PublicDescription = fi.PublicDescription,
        DateFound = fi.DateFound,
        Status = fi.Status,
        CreatedAt = fi.CreatedAt
    };

    private readonly AppDbContext _db;

    public FoundItemService(AppDbContext db) => _db = db;

    public async Task<PagedResult<PublicFoundItemDto>> SearchAvailableAsync(FoundItemSearchQuery query)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate.Value > query.ToDate.Value)
            throw new AppException("Start date must be on or before end date.", StatusCodes.Status400BadRequest);

        var sort = string.IsNullOrWhiteSpace(query.Sort) ? "newest" : query.Sort.Trim().ToLowerInvariant();
        if (sort is not ("newest" or "oldest" or "title" or "reference"))
            throw new AppException("Invalid sort option. Use newest, oldest, title, or reference.", StatusCodes.Status400BadRequest);

        var (page, pageSize) = PaginationHelper.Normalize(query.Page, query.PageSize);

        var itemsQuery = _db.FoundItems
            .AsNoTracking()
            .Where(fi => fi.Status == "Available");

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim().ToLowerInvariant();
            itemsQuery = itemsQuery.Where(fi =>
                fi.Title.ToLower().Contains(keyword) ||
                fi.PublicDescription.ToLower().Contains(keyword) ||
                fi.ReferenceCode.ToLower().Contains(keyword));
        }

        if (query.CategoryId.HasValue)
            itemsQuery = itemsQuery.Where(fi => fi.CategoryId == query.CategoryId.Value);

        if (query.LocationId.HasValue)
            itemsQuery = itemsQuery.Where(fi => fi.LocationId == query.LocationId.Value);

        if (query.FromDate.HasValue)
            itemsQuery = itemsQuery.Where(fi => fi.DateFound >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            itemsQuery = itemsQuery.Where(fi => fi.DateFound <= query.ToDate.Value);

        var totalCount = await itemsQuery.CountAsync();
        var skip = PaginationHelper.GetSkip(page, pageSize, totalCount);

        var items = skip is null
            ? new List<PublicFoundItemDto>()
            : await Order(itemsQuery, sort)
                .Skip(skip.Value)
                .Take(pageSize)
                .Select(PublicProjection)
                .ToListAsync();

        return PaginationHelper.Create(items, totalCount, page, pageSize);
    }

    public async Task<PublicFoundItemDto> GetAvailableByIdAsync(int foundItemId)
    {
        var item = await _db.FoundItems
            .AsNoTracking()
            .Where(fi => fi.FoundItemId == foundItemId && fi.Status == "Available")
            .Select(PublicProjection)
            .FirstOrDefaultAsync();

        if (item is null)
            throw new AppException("Found item not found.", StatusCodes.Status404NotFound);

        return item;
    }

    public async Task<FoundItemResponseDto> UpdatePendingFoundItemAsync(
        int foundItemId, int userId, UpdateFoundItemRequest request)
    {
        var item = await _db.FoundItems.FirstOrDefaultAsync(fi => fi.FoundItemId == foundItemId);
        if (item is null)
            throw new AppException("Found item not found.", StatusCodes.Status404NotFound);

        if (item.FoundByUserId != userId)
            throw new AppException("You can only modify your own found item reports.", StatusCodes.Status403Forbidden);

        if (item.Status != "Pending Verification")
            throw new AppException("Only found items pending verification can be modified.", StatusCodes.Status409Conflict);

        if (!request.DateFound.HasValue)
            throw new AppException("Date found is required.", StatusCodes.Status400BadRequest);

        if (request.DateFound.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new AppException("Date found cannot be in the future.", StatusCodes.Status400BadRequest);

        var title = request.Title.Trim();
        var publicDescription = request.PublicDescription.Trim();
        if (string.IsNullOrWhiteSpace(title))
            throw new AppException("Title is required.", StatusCodes.Status400BadRequest);
        if (title.Length > 100)
            throw new AppException("Title cannot exceed 100 characters.", StatusCodes.Status400BadRequest);
        if (string.IsNullOrWhiteSpace(publicDescription))
            throw new AppException("Public description is required.", StatusCodes.Status400BadRequest);
        if (publicDescription.Length > 1000)
            throw new AppException("Public description cannot exceed 1000 characters.", StatusCodes.Status400BadRequest);
        if (request.PrivateDetails is { Length: > 1000 })
            throw new AppException("Private details cannot exceed 1000 characters.", StatusCodes.Status400BadRequest);

        var (category, location) = await ReferenceValidationHelper.EnsureActiveReferencesAsync(
            _db, request.CategoryId, request.LocationId);

        item.Title = title;
        item.PublicDescription = publicDescription;
        item.PrivateDetails = string.IsNullOrWhiteSpace(request.PrivateDetails)
            ? null
            : request.PrivateDetails.Trim();
        item.CategoryId = request.CategoryId;
        item.LocationId = request.LocationId;
        item.DateFound = request.DateFound.Value;

        await _db.SaveChangesAsync();

        return new FoundItemResponseDto
        {
            FoundItemId = item.FoundItemId,
            ReferenceCode = item.ReferenceCode,
            CategoryId = item.CategoryId,
            CategoryName = category.CategoryName,
            LocationId = item.LocationId,
            LocationName = location.LocationName,
            Title = item.Title,
            PublicDescription = item.PublicDescription,
            DateFound = item.DateFound,
            Status = item.Status,
            CreatedAt = item.CreatedAt
        };
    }

    public async Task WithdrawPendingFoundItemAsync(int foundItemId, int userId)
    {
        var item = await _db.FoundItems.FirstOrDefaultAsync(fi => fi.FoundItemId == foundItemId);
        if (item is null)
            throw new AppException("Found item not found.", StatusCodes.Status404NotFound);

        if (item.FoundByUserId != userId)
            throw new AppException("You can only withdraw your own found item reports.", StatusCodes.Status403Forbidden);

        if (item.Status != "Pending Verification")
            throw new AppException("Only found items pending verification can be withdrawn.", StatusCodes.Status409Conflict);

        _db.FoundItems.Remove(item);
        await _db.SaveChangesAsync();
    }

    private static IQueryable<FoundItem> Order(IQueryable<FoundItem> query, string sort) => sort switch
    {
        "oldest" => query.OrderBy(fi => fi.DateFound).ThenBy(fi => fi.FoundItemId),
        "title" => query.OrderBy(fi => fi.Title).ThenBy(fi => fi.FoundItemId),
        "reference" => query.OrderBy(fi => fi.ReferenceCode).ThenBy(fi => fi.FoundItemId),
        _ => query.OrderByDescending(fi => fi.DateFound).ThenByDescending(fi => fi.FoundItemId)
    };
}
