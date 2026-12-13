using ChanguitoApp.Application.DTOs.User;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.User
{
    public class UpdateUserRoleDtoValidator : AbstractValidator<UpdateUserRoleDto>
    {
        public UpdateUserRoleDtoValidator()
        {
            RuleFor(x => x.Role)
                .IsInEnum().WithMessage("El rol indicado no es válido.");
        }
    }
}
