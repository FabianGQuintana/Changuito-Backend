using ChanguitoApp.Application.DTOs.Schedule;
using FluentValidation;

namespace ChanguitoApp.Application.Validators.Schedule
{
    public class UpdateScheduleDtoValidator : AbstractValidator<UpdateScheduleDto>
    {
        public UpdateScheduleDtoValidator()
        {
            RuleFor(x => x.Day)
                .IsInEnum().WithMessage("El día de la semana no es válido.");

            RuleFor(x => x.Closing)
                .GreaterThan(x => x.Opening)
                .WithMessage("La hora de cierre debe ser posterior a la hora de apertura.");
        }
    }
}