using System;

namespace ChanguitoApp.Application.Common.Exceptions
{
    /// <summary>
    /// Se lanza cuando el recurso solicitado no existe (o está borrado lógicamente).
    /// </summary>
    public sealed class NotFoundException : AppException
    {
        public NotFoundException(string message) : base(message) { }

        public static NotFoundException For(string entityName, Guid id)
            => new($"{entityName} con id '{id}' no fue encontrado.");
    }
}
