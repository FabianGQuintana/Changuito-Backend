using ChanguitoApp.Application.DTOs.Review;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Review
{
    public class CreateReviewDtoValidator : AbstractValidator<CreateReviewDto>
    {
        public CreateReviewDtoValidator()
        {
            RuleFor(x => x.RetailId)
                .NotEmpty().WithMessage("El comercio (RetailId) es obligatorio.");

            RuleFor(x => x.Score)
                .InclusiveBetween(1, 5).WithMessage("El puntaje debe estar entre 1 y 5.");

            RuleFor(x => x.Commentary)
                .MaximumLength(1000).WithMessage("El comentario no puede superar los 1000 caracteres.")
                .When(x => !string.IsNullOrEmpty(x.Commentary));
        }
    }
}
