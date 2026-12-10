namespace ChanguitoApp.Application.DTOs.Review
{
    public class ReviewResponseDto
    {
        public Guid Id { get; set; }
        public int Score { get; set; }
        public string? Commentary { get; set; }
        public Guid UserId { get; set; }
        public string? UserName { get; set; }
        public Guid RetailId { get; set; }
        public string? RetailName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
    }
}
