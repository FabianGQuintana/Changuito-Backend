namespace ChanguitoApp.Application.DTOs.Schedule
{
    public class CreateScheduleDto
    {
        public DayOfWeek Day { get; set; }
        public TimeOnly Opening { get; set; }
        public TimeOnly Closing { get; set; }
        public Guid RetailId { get; set; }
    }
}