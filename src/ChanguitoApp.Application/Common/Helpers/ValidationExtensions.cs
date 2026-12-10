using ChanguitoApp.Application.Common.Exceptions;
using FluentValidation;
using AppValidationException = ChanguitoApp.Application.Common.Exceptions.ValidationException;

namespace ChanguitoApp.Application.Common.Helpers
{
    /// <summary>
    /// Ejecuta validadores de FluentValidation y traduce los errores al modelo
    /// de excepciones propias de la aplicación.
    /// </summary>
    public static class ValidationExtensions
    {
        public static async Task ValidateRequestAsync<T>(
            this IValidator<T> validator,
            T instance,
            CancellationToken ct = default)
        {
            var result = await validator.ValidateAsync(instance, ct);
            if (result.IsValid) return;

            var errors = result.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray());

            throw new AppValidationException(errors);
        }
    }
}
