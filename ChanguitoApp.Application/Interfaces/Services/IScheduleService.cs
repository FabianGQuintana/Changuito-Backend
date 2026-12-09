using ChanguitoApp.Application.DTOs.Schedule;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IScheduleService
    {
        Task<ScheduleResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<ScheduleResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<ScheduleResponseDto> CreateAsync(CreateScheduleDto dto, CancellationToken ct = default);
        Task<ScheduleResponseDto> UpdateAsync(Guid id, UpdateScheduleDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
