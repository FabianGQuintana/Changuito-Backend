using ChanguitoApp.Application.DTOs.Report;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Report
{
    public class CreateReportDtoValidator : AbstractValidator<CreateReportDto>
    {
        public CreateReportDtoValidator()
        {
            RuleFor(x => x.PriceId)
                .NotEmpty().WithMessage("El precio reportado (PriceId) es obligatorio.");

            RuleFor(x => x.NewValue)
                .GreaterThan(0).WithMessage("El nuevo precio sugerido debe ser mayor a 0.")
                .PrecisionScale(18, 2, ignoreTrailingZeros: true)
                .WithMessage("El nuevo precio puede tener hasta 18 dígitos en total y como máximo 2 decimales.");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("La descripción no puede superar los 1000 caracteres.")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }
}
