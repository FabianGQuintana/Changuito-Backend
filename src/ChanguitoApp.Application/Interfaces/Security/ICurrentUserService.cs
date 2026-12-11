namespace ChanguitoApp.Application.Interfaces.Security
{
    /// <summary>
    /// Datos del usuario autenticado en la petición actual.
    /// Se obtiene siempre desde el token, nunca desde el cliente.
    /// </summary>
    public interface ICurrentUserService
    {
        Guid? UserId { get; }
        string? Email { get; }
        string? Role { get; }
        bool IsAuthenticated { get; }
        bool IsInRole(string role);
    }
}
