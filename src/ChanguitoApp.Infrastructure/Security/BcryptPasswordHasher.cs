using ChanguitoApp.Application.Interfaces.Security;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.Infrastructure.Security
{
    /// <summary>
    /// Implementación de hashing de contraseñas con BCrypt.Net-Next.
    /// El work factor se configura en Security:PasswordHasher:WorkFactor.
    /// </summary>
    public class BcryptPasswordHasher : IPasswordHasher
    {
        private readonly int _workFactor;

        public BcryptPasswordHasher(IOptions<PasswordHasherSettings> options)
        {
            _workFactor = options.Value.WorkFactor;
        }

        public string Hash(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException("La contraseña no puede estar vacía.", nameof(password));
            }

            return BCrypt.Net.BCrypt.HashPassword(password, _workFactor);
        }

        public bool Verify(string password, string passwordHash)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(passwordHash))
            {
                return false;
            }

            try
            {
                return BCrypt.Net.BCrypt.Verify(password, passwordHash);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                // Hash con formato inválido: se trata como credencial inválida.
                return false;
            }
        }
    }
}
