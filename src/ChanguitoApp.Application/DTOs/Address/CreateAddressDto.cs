namespace ChanguitoApp.Application.DTOs.Address
{
    public class CreateAddressDto
    {
        public string Latitude { get; set; } = string.Empty;
        public string Longitude { get; set; } = string.Empty;
        public string StreetName { get; set; } = string.Empty;
        public int RetailNumberStreet { get; set; }
        public Guid RetailId { get; set; }
    }
}