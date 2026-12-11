namespace ChanguitoApp.Application.Common.Options
{
    /// <summary>
    /// Parámetros de seguridad de autenticación: vigencia de refresh tokens
    /// y política de bloqueo temporal tras intentos fallidos de login.
    /// </summary>
    public class AuthSecurityOptions
    {
        public const string SectionName = "Security:Auth";

        public int RefreshTokenDays { get; set; } = 7;
        public int MaxFailedLoginAttempts { get; set; } = 5;
        public int LockoutMinutes { get; set; } = 15;
    }
}
