using ChanguitoApp.Application.DTOs.Comparison;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Comparison
{
    public class CompareListDtoValidator : AbstractValidator<CompareListDto>
    {
        public CompareListDtoValidator()
        {
            RuleFor(x => x.Items)
                .NotEmpty().WithMessage("La lista tiene que tener al menos un producto.")
                .Must(i => i.Count <= 200).WithMessage("La lista no puede tener más de 200 productos.");

            RuleForEach(x => x.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.ProductId)
                    .NotEmpty().WithMessage("El producto (ProductId) es obligatorio.");
                item.RuleFor(i => i.Amount)
                    .GreaterThan(0).WithMessage("La cantidad debe ser mayor a 0.");
            });
        }
    }
}
