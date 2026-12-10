namespace ChanguitoApp.Infrastructure.Security
{
    /// <summary>
    /// Configuración del access token JWT. La clave secreta se lee desde
    /// User Secrets o variables de entorno y nunca se versiona.
    /// </summary>
    public class JwtSettings
    {
        public const string SectionName = "Jwt";

        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public int AccessTokenMinutes { get; set; } = 15;
    }
}
