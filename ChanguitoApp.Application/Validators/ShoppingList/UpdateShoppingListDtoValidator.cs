using ChanguitoApp.Application.DTOs.ShoppingList;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.ShoppingList
{
    public class UpdateShoppingListDtoValidator : AbstractValidator<UpdateShoppingListDto>
    {
        public UpdateShoppingListDtoValidator()
        {
            RuleFor(x => x.NameList)
                .NotEmpty().WithMessage("El nombre de la lista es obligatorio.")
                .MaximumLength(100).WithMessage("El nombre de la lista no puede superar los 100 caracteres.");

            RuleFor(x => x.ReferencePrice)
                .GreaterThanOrEqualTo(0).WithMessage("El precio de referencia no puede ser negativo.")
                .PrecisionScale(18, 2, ignoreTrailingZeros: true)
                .WithMessage("El precio de referencia puede tener hasta 18 dígitos en total y como máximo 2 decimales.");
        }
    }
}
