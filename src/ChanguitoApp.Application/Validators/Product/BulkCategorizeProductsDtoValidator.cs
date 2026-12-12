using ChanguitoApp.Application.DTOs.Product;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Product
{
    public class BulkCategorizeProductsDtoValidator : AbstractValidator<BulkCategorizeProductsDto>
    {
        public const int MaxProductIds = 5000;

        public BulkCategorizeProductsDtoValidator()
        {
            RuleFor(x => x.CategoryId)
                .NotEmpty().WithMessage("La categoría destino (CategoryId) es obligatoria.");

            RuleFor(x => x)
                .Must(x => (x.ProductIds is { Count: > 0 })
                           || !string.IsNullOrWhiteSpace(x.NameContains)
                           || !string.IsNullOrWhiteSpace(x.Brand)
                           || x.OnlyUncategorized)
                .WithName("Criterio")
                .WithMessage("Indique al menos un criterio: ProductIds, NameContains, Brand u OnlyUncategorized.");

            RuleFor(x => x.ProductIds)
                .Must(ids => ids!.Count <= MaxProductIds)
                .WithMessage($"Se pueden enviar como máximo {MaxProductIds} productos por operación.")
                .Must(ids => ids!.All(id => id != Guid.Empty))
                .WithMessage("ProductIds contiene identificadores vacíos.")
                .When(x => x.ProductIds is { Count: > 0 });

            RuleFor(x => x.NameContains)
                .MinimumLength(2).WithMessage("NameContains debe tener al menos 2 caracteres.")
                .MaximumLength(100).WithMessage("NameContains no puede superar los 100 caracteres.")
                .When(x => !string.IsNullOrWhiteSpace(x.NameContains));

            RuleFor(x => x.Brand)
                .MaximumLength(100).WithMessage("Brand no puede superar los 100 caracteres.")
                .When(x => !string.IsNullOrWhiteSpace(x.Brand));
        }
    }
}
