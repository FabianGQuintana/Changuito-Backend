using System;
using System.Collections.Generic;

namespace ChanguitoApp.Application.Common.Exceptions
{
    /// <summary>
    /// Error de validación de datos de entrada. Contiene los errores agrupados
    /// por propiedad para poder exponerlos en ProblemDetails.
    /// </summary>
    public sealed class ValidationException : AppException
    {
        public IReadOnlyDictionary<string, string[]> Errors { get; }

        public ValidationException(IReadOnlyDictionary<string, string[]> errors)
            : base("Se produjeron uno o más errores de validación.")
        {
            Errors = errors ?? throw new ArgumentNullException(nameof(errors));
        }

        public ValidationException(string propertyName, string error)
            : this(new Dictionary<string, string[]> { [propertyName] = new[] { error } }) { }
    }
}
