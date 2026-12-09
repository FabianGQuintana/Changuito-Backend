namespace ChanguitoApp.Application.DTOs.Schedule
{
    public class ScheduleResponseDto
    {
        public Guid Id { get; set; }
        public DayOfWeek Day { get; set; }
        public TimeOnly Opening { get; set; }
        public TimeOnly Closing { get; set; }
        public Guid RetailId { get; set; }
        public string? RetailName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
    }
}