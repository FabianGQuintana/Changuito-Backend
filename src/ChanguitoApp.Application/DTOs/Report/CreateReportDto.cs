namespace ChanguitoApp.Application.DTOs.Report
{
    public class CreateReportDto
    {
        public Guid PriceId { get; set; }
        public decimal NewValue { get; set; }
        public string? Description { get; set; }
    }
}
