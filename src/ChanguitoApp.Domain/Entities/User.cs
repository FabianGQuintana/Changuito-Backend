using System;


namespace ChanguitoApp.Domain.Entities
{
    public class User : BaseEntity
    {
        public required string Name { get; set; }
        public required string LastName { get; set; }
        public required string Email { get; set; }
        public required string PasswordHash { get; set; }

        // Bloqueo temporal por intentos fallidos de login
        public int FailedLoginAttempts { get; set; }
        public DateTime? LockoutEndUtc { get; set; }

        //Fk
        public Guid RoleId { get; set; }

        //Navigation Property
        public Role Role { get; set; } = null!;
        public ICollection<Report> Reports { get; set; } = new List<Report>();
        public ICollection<CustomCategory> CustomCategories { get;  set; }
            = new List<CustomCategory>();
        public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();

        public bool IsLockedOut(DateTime utcNow)
            => LockoutEndUtc.HasValue && LockoutEndUtc.Value > utcNow;

        public void RecordFailedLogin(int maxFailedAttempts, TimeSpan lockoutDuration, DateTime utcNow)
        {
            // Si un bloqueo previo ya expiró, reiniciamos el contador antes de sumar el nuevo intento fallido.
            if (LockoutEndUtc.HasValue && LockoutEndUtc.Value <= utcNow)
            {
                FailedLoginAttempts = 0;
                LockoutEndUtc = null;
            }

            FailedLoginAttempts++;

            if (FailedLoginAttempts >= maxFailedAttempts)
            {
                LockoutEndUtc = utcNow.Add(lockoutDuration);
            }
        }

        public void ResetFailedLoginAttempts()
        {
            FailedLoginAttempts = 0;
            LockoutEndUtc = null;
        }
    }
}
