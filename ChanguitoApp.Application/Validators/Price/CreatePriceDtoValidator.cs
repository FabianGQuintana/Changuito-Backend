using ChanguitoApp.Application.DTOs.Price;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Price
{
    public class CreatePriceDtoValidator : AbstractValidator<CreatePriceDto>
    {
        public CreatePriceDtoValidator()
        {
            RuleFor(x => x.Value)
                .GreaterThan(0).WithMessage("El precio debe ser mayor a 0.")
                .PrecisionScale(18, 2, ignoreTrailingZeros: true)
                .WithMessage("El precio puede tener hasta 18 dígitos en total y como máximo 2 decimales.");

            RuleFor(x => x.Source)
                .NotEmpty().WithMessage("El origen del precio (Source) es obligatorio.")
                .MaximumLength(100).WithMessage("El origen del precio no puede superar los 100 caracteres.");

            RuleFor(x => x.Quantity)
                .NotEmpty().WithMessage("La cantidad/presentación (Quantity) es obligatoria.")
                .MaximumLength(50).WithMessage("La cantidad no puede superar los 50 caracteres.");

            RuleFor(x => x.RetailId)
                .NotEmpty().WithMessage("El comercio (RetailId) es obligatorio.");

            RuleFor(x => x.ProductId)
                .NotEmpty().WithMessage("El producto (ProductId) es obligatorio.");
        }
    }
}