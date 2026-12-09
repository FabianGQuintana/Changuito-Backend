using ChanguitoApp.Application.DTOs.Product;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Product
{
    public class CreateProductDtoValidator : AbstractValidator<CreateProductDto>
    {
        public CreateProductDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("El nombre del producto es obligatorio.")
                .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

            RuleFor(x => x.Brand)
                .NotEmpty().WithMessage("La marca del producto es obligatoria.")
                .MaximumLength(100).WithMessage("La marca no puede superar los 100 caracteres.");

            RuleFor(x => x.UnitOfMeasurement)
                .NotEmpty().WithMessage("La unidad de medida es obligatoria.")
                .MaximumLength(20).WithMessage("La unidad de medida no puede superar los 20 caracteres.");

            RuleFor(x => x.Image)
                .NotEmpty().WithMessage("La imagen del producto es obligatoria.")
                .MaximumLength(500).WithMessage("La ruta o URL de la imagen no puede superar los 500 caracteres.");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("La descripción no puede superar los 1000 caracteres.")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.CategoryId)
                .NotEmpty().WithMessage("La categoría (CategoryId) es obligatoria.");
        }
    }
}