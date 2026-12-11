namespace ChanguitoApp.Domain.Entities
{
    /// <summary>
    /// Refresh token persistido en base de datos únicamente como hash SHA-256.
    /// Soporta rotación, detección de reutilización y revocación explícita.
    /// </summary>
    public class RefreshToken : BaseEntity
    {
        public required string TokenHash { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public DateTime? RevokedAtUtc { get; set; }
        public string? ReplacedByTokenHash { get; set; }
        public string? RevocationReason { get; set; }

        // Fk
        public Guid UserId { get; set; }

        // Navigation Property
        public User User { get; set; } = null!;

        public bool IsRevoked => RevokedAtUtc.HasValue;
        public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresAtUtc;
        public bool IsActive(DateTime utcNow) => !IsRevoked && !IsExpired(utcNow);

        public void Revoke(DateTime utcNow, string? reason = null, string? replacedByTokenHash = null)
        {
            RevokedAtUtc = utcNow;
            RevocationReason = reason;
            ReplacedByTokenHash = replacedByTokenHash;
        }
    }
}
