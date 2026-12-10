using ChanguitoApp.Application.DTOs.Retail;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Retail
{
    public class UpdateRetailDtoValidator : AbstractValidator<UpdateRetailDto>
    {
        public UpdateRetailDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("El nombre del comercio es obligatorio.")
                .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

            RuleFor(x => x.Zone)
                .NotEmpty().WithMessage("La zona es obligatoria.")
                .MaximumLength(100).WithMessage("La zona no puede superar los 100 caracteres.");

            RuleFor(x => x.DataSource)
                .MaximumLength(100).WithMessage("El origen de datos no puede superar los 100 caracteres.")
                .When(x => !string.IsNullOrEmpty(x.DataSource));

            RuleFor(x => x.URL)
                .MaximumLength(500).WithMessage("La URL no puede superar los 500 caracteres.")
                .Must(BeValidUrl).WithMessage("La URL debe comenzar con http:// o https://.")
                .When(x => !string.IsNullOrEmpty(x.URL));
        }

        private static bool BeValidUrl(string? url)
            => Uri.TryCreate(url, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}