using ChanguitoApp.Application.DTOs.Auth;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Auth
{
    public class RevokeTokenRequestDtoValidator : AbstractValidator<RevokeTokenRequestDto>
    {
        public RevokeTokenRequestDtoValidator()
        {
            RuleFor(x => x.RefreshToken)
                .NotEmpty().WithMessage("El refresh token es obligatorio.");
        }
    }
}
