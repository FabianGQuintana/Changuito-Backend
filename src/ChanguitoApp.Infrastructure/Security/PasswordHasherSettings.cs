namespace ChanguitoApp.Infrastructure.Security
{
    /// <summary>
    /// Configuración del hashing de contraseñas con BCrypt.
    /// El work factor es configurable y tiene un valor razonable por defecto.
    /// </summary>
    public class PasswordHasherSettings
    {
        public const string SectionName = "Security:PasswordHasher";

        public int WorkFactor { get; set; } = 12;
    }
}
