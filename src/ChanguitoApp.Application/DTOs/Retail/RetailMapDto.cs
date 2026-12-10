namespace ChanguitoApp.Application.DTOs.Retail
{
    /// <summary>Datos mínimos de un comercio para dibujar su marcador en el mapa.</summary>
    public class RetailMapDto
    {
        public Guid RetailId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Chain { get; set; }
        public string Zone { get; set; } = string.Empty;
        public string? URL { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string Address { get; set; } = string.Empty;
    }
}
