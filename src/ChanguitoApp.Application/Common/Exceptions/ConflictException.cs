using System;

namespace ChanguitoApp.Application.Common.Exceptions
{
    /// <summary>
    /// Se lanza cuando la operación entra en conflicto con el estado actual
    /// de los datos (duplicados, relaciones en uso, etc.).
    /// </summary>
    public sealed class ConflictException : AppException
    {
        public ConflictException(string message) : base(message) { }
    }
}
