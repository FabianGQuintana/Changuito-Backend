namespace ChanguitoApp.Application.DTOs.Retail
{
    public class UpdateRetailDto
    {
        public string Name { get; set; } = string.Empty;
        public string Zone { get; set; } = string.Empty;
        public string? DataSource { get; set; }
        public string? URL { get; set; }
    }
}