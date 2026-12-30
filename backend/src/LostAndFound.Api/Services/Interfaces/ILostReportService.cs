using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.LostReports;

namespace LostAndFound.Api.Services.Interfaces;

public interface ILostReportService
{
    Task<UpdatedLostReportResponseDto> UpdateLostReportAsync(int lostReportId, int userId, UpdateLostReportRequest request);
    Task<UpdatedLostReportResponseDto> ReplacePhotoAsync(int lostReportId, int userId, IFormFile photo);
    Task<UpdatedLostReportResponseDto> RemovePhotoAsync(int lostReportId, int userId);
    Task<CancelLostReportResponseDto> CancelLostReportAsync(int lostReportId, int userId);
    Task<PagedResult<LostReportDetailDto>> GetMyLostReportsAsync(int userId, string? status, int page, int pageSize);
    Task<LostReportDetailDto> GetLostReportByIdAsync(int lostReportId, int userId);
}
