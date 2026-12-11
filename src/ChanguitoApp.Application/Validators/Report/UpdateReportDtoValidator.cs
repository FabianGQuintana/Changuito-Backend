using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Domain.Enums;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Report
{
    public class UpdateReportDtoValidator : AbstractValidator<UpdateReportDto>
    {
        public UpdateReportDtoValidator()
        {
            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("El estado del reporte no es válido.")
                .NotEqual(StatusReport.Pending)
                .WithMessage("Al resolver un reporte, el estado debe ser aprobado o rechazado.");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("La descripción no puede superar los 1000 caracteres.")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.ResolutionNote)
                .MaximumLength(1000).WithMessage("La nota de resolución no puede superar los 1000 caracteres.")
                .When(x => !string.IsNullOrEmpty(x.ResolutionNote));
        }
    }
}
