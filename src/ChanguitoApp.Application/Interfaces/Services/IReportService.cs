using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IReportService
    {
        Task<ReportResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<ReportResponseDto>> GetAllAsync(StatusReport? status = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
        Task<List<ReportResponseDto>> GetPendingAsync(CancellationToken ct = default);
        Task<List<ReportResponseDto>> GetHistoryAsync(StatusReport? status = null, CancellationToken ct = default);
        Task<ReportResponseDto> CreateAsync(CreateReportDto dto, CancellationToken ct = default);
        Task<ReportResponseDto> UpdateAsync(Guid id, UpdateReportDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
