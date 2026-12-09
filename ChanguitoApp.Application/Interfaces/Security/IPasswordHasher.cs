namespace ChanguitoApp.Application.Interfaces.Security
{
    /// <summary>
    /// Abstracción de hashing de contraseñas. La implementación concreta vive en Infrastructure.
    /// </summary>
    public interface IPasswordHasher
    {
        string Hash(string password);
        bool Verify(string password, string passwordHash);
    }
}
