using ChanguitoApp.Application.DTOs.CustomCategory;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.CustomCategory
{
    public class CreateCustomCategoryDtoValidator : AbstractValidator<CreateCustomCategoryDto>
    {
        public CreateCustomCategoryDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("El nombre de la categoría personalizada es obligatorio.")
                .MaximumLength(50).WithMessage("El nombre no puede superar los 50 caracteres.");
        }
    }
}