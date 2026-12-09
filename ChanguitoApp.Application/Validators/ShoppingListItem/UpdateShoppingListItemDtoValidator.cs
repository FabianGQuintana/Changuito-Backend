using ChanguitoApp.Application.DTOs.ShoppingListItem;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.ShoppingListItem
{
    public class UpdateShoppingListItemDtoValidator : AbstractValidator<UpdateShoppingListItemDto>
    {
        public UpdateShoppingListItemDtoValidator()
        {
            RuleFor(x => x.Amount)
                .GreaterThan(0).WithMessage("La cantidad debe ser mayor a 0.")
                .PrecisionScale(18, 2, ignoreTrailingZeros: true)
                .WithMessage("La cantidad puede tener hasta 18 dígitos en total y como máximo 2 decimales.");
        }
    }
}
