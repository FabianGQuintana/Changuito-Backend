using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Application.DTOs.Report
{
    public class ReportResponseDto
    {
        public Guid Id { get; set; }
        public StatusReport Status { get; set; }
        public string? Description { get; set; }
        public decimal NewValue { get; set; }
        public Guid UserId { get; set; }
        public string? UserName { get; set; }
        public Guid PriceId { get; set; }
        public decimal? CurrentPriceValue { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
    }
}
