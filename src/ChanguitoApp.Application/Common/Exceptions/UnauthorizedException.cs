using System;

namespace ChanguitoApp.Application.Common.Exceptions
{
    /// <summary>
    /// Se lanza cuando el usuario no está autenticado o las credenciales son inválidas.
    /// </summary>
    public sealed class UnauthorizedException : AppException
    {
        public UnauthorizedException(string message = "No autorizado.") : base(message) { }
    }
}
