using ChanguitoApp.Application.DTOs.Role;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Role
{
    public class CreateRoleDtoValidator : AbstractValidator<CreateRoleDto>
    {
        public CreateRoleDtoValidator()
        {
            RuleFor(x => x.NameRol)
                .IsInEnum().WithMessage("El rol indicado no es válido.");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("La descripción no puede superar los 500 caracteres.")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }
}
