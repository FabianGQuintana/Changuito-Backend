using ChanguitoApp.Application.DTOs.Schedule;

namespace ChanguitoApp.Application.DTOs.Retail
{
    public class RetailResponseDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Zone { get; set; } = string.Empty;
        public string? DataSource { get; set; }
        public string? URL { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
        public List<ScheduleResponseDto>? Schedules { get; set; }
    }
}