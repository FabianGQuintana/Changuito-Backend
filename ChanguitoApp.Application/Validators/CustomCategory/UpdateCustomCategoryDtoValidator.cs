using ChanguitoApp.Application.DTOs.CustomCategory;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.CustomCategory
{
    public class UpdateCustomCategoryDtoValidator : AbstractValidator<UpdateCustomCategoryDto>
    {
        public UpdateCustomCategoryDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("El nombre de la categoría personalizada es obligatorio.")
                .MaximumLength(50).WithMessage("El nombre no puede superar los 50 caracteres.");
        }
    }
}