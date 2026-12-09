using System;

namespace ChanguitoApp.Application.Common.Exceptions
{
    /// <summary>
    /// Se lanza cuando el usuario está autenticado pero no tiene permisos
    /// para realizar la operación solicitada.
    /// </summary>
    public sealed class ForbiddenException : AppException
    {
        public ForbiddenException(string message = "No tiene permiso para realizar esta operación.")
            : base(message) { }
    }
}
