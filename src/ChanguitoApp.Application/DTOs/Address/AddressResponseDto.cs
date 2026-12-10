namespace ChanguitoApp.Application.DTOs.Address
{
    public class AddressResponseDto
    {
        public Guid Id { get; set; }
        public string Latitude { get; set; } = string.Empty;
        public string Longitude { get; set; } = string.Empty;
        public string StreetName { get; set; } = string.Empty;
        public int RetailNumberStreet { get; set; }
        public Guid RetailId { get; set; }
        public string? RetailName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
    }
}