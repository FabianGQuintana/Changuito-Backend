namespace ChanguitoApp.Application.DTOs.Schedule
{
    public class UpdateScheduleDto
    {
        public DayOfWeek Day { get; set; }
        public TimeOnly Opening { get; set; }
        public TimeOnly Closing { get; set; }
    }
}