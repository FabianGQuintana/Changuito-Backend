using ChanguitoApp.Application.DTOs.Report;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IReportService
    {
        Task<ReportResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<ReportResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<ReportResponseDto> CreateAsync(CreateReportDto dto, CancellationToken ct = default);
        Task<ReportResponseDto> UpdateAsync(Guid id, UpdateReportDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
