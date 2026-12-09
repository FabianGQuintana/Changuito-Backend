namespace ChanguitoApp.Application.DTOs.Review
{
    public class CreateReviewDto
    {
        public Guid RetailId { get; set; }
        public int Score { get; set; }
        public string? Commentary { get; set; }
    }
}
