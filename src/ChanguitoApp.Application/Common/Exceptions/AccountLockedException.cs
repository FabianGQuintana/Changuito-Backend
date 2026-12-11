namespace ChanguitoApp.Application.Common.Exceptions
{
    /// <summary>
    /// Error 423: la cuenta está bloqueada temporalmente por múltiples intentos fallidos de inicio de sesión.
    /// </summary>
    public class AccountLockedException : AppException
    {
        public DateTime? LockoutEndUtc { get; }

        public AccountLockedException(string message, DateTime? lockoutEndUtc = null)
            : base(message)
        {
            LockoutEndUtc = lockoutEndUtc;
        }
    }
}
