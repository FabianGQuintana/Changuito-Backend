using System;

namespace ChanguitoApp.Application.Common.Exceptions
{
    /// <summary>
    /// Excepción base para los errores controlados de la aplicación.
    /// El middleware global la traduce a una respuesta ProblemDetails.
    /// </summary>
    public abstract class AppException : Exception
    {
        protected AppException(string message) : base(message) { }

        protected AppException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
