using System.Globalization;
using ChanguitoApp.Application.DTOs.Address;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Address
{
    public class CreateAddressDtoValidator : AbstractValidator<CreateAddressDto>
    {
        public CreateAddressDtoValidator()
        {
            RuleFor(x => x.Latitude)
                .NotEmpty().WithMessage("La latitud es obligatoria.")
                .MaximumLength(50).WithMessage("La latitud no puede superar los 50 caracteres.")
                .Must(BeValidLatitude).WithMessage("La latitud debe ser un número válido entre -90 y 90 (usar punto decimal).");

            RuleFor(x => x.Longitude)
                .NotEmpty().WithMessage("La longitud es obligatoria.")
                .MaximumLength(50).WithMessage("La longitud no puede superar los 50 caracteres.")
                .Must(BeValidLongitude).WithMessage("La longitud debe ser un número válido entre -180 y 180 (usar punto decimal).");

            RuleFor(x => x.StreetName)
                .NotEmpty().WithMessage("El nombre de la calle es obligatorio.")
                .MaximumLength(100).WithMessage("El nombre de la calle no puede superar los 100 caracteres.");

            RuleFor(x => x.RetailNumberStreet)
                .GreaterThan(0).WithMessage("La altura de la calle debe ser mayor a 0.");

            RuleFor(x => x.RetailId)
                .NotEmpty().WithMessage("El comercio (RetailId) es obligatorio.");
        }

        private static bool BeValidLatitude(string value)
            => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
               && lat >= -90 && lat <= 90;

        private static bool BeValidLongitude(string value)
            => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon)
               && lon >= -180 && lon <= 180;
    }
}