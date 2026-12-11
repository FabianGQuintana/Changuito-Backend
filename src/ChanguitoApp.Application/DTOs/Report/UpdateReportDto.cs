using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Application.DTOs.Report
{
    public class UpdateReportDto
    {
        public StatusReport Status { get; set; }
        public string? Description { get; set; }
        public string? ResolutionNote { get; set; }
    }
}
