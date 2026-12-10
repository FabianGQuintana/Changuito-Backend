using ChanguitoApp.Application.DTOs.ProductCustomCategory;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.ProductCustomCategory
{
    public class CreateProductCustomCategoryDtoValidator : AbstractValidator<CreateProductCustomCategoryDto>
    {
        public CreateProductCustomCategoryDtoValidator()
        {
            RuleFor(x => x.CustomCategoryId)
                .NotEmpty().WithMessage("La categoría personalizada (CustomCategoryId) es obligatoria.");

            RuleFor(x => x.ProductId)
                .NotEmpty().WithMessage("El producto (ProductId) es obligatorio.");
        }
    }
}
