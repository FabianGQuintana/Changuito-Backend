using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Schedule;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Horarios de comercios. Lectura autenticada, escritura solo Admin.
    /// Valida que no se superpongan franjas del mismo día para el mismo comercio.
    /// </summary>
    public class ScheduleService : IScheduleService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateScheduleDto> _createValidator;
        private readonly IValidator<UpdateScheduleDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public ScheduleService(
            IUnitOfWork unitOfWork,
            IValidator<CreateScheduleDto> createValidator,
            IValidator<UpdateScheduleDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<ScheduleResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var schedule = await _unitOfWork.Schedules.GetByIdWithRetailAsync(id, ct)
                ?? throw NotFoundException.For("Horario", id);

            return schedule.ToDto();
        }

        public async Task<List<ScheduleResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var schedules = await _unitOfWork.Schedules.GetAllAsync(ct);
            return schedules.ToDtoList();
        }

        public async Task<ScheduleResponseDto> CreateAsync(CreateScheduleDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _createValidator.ValidateRequestAsync(dto, ct);

            var retail = await _unitOfWork.Retails.GetByIdAsync(dto.RetailId, ct)
                ?? throw new NotFoundException("El comercio indicado no existe.");

            if (await _unitOfWork.Schedules.ExistsOverlapAsync(
                    dto.RetailId, dto.Day, dto.Opening, dto.Closing, null, ct))
            {
                throw new ConflictException("El horario se superpone con otra franja del mismo día para ese comercio.");
            }

            var schedule = dto.ToEntity();
            schedule.Retail = retail;

            await _unitOfWork.Schedules.AddAsync(schedule, ct);
            await _unitOfWork.SaveAsync(ct);

            return schedule.ToDto();
        }

        public async Task<ScheduleResponseDto> UpdateAsync(Guid id, UpdateScheduleDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var schedule = await _unitOfWork.Schedules.GetByIdWithRetailAsync(id, ct)
                ?? throw NotFoundException.For("Horario", id);

            if (await _unitOfWork.Schedules.ExistsOverlapAsync(
                    schedule.RetailId, dto.Day, dto.Opening, dto.Closing, id, ct))
            {
                throw new ConflictException("El horario se superpone con otra franja del mismo día para ese comercio.");
            }

            schedule.ApplyUpdate(dto);
            _unitOfWork.Schedules.Update(schedule);
            await _unitOfWork.SaveAsync(ct);

            return schedule.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            _ = await _unitOfWork.Schedules.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Horario", id);

            var deleted = await _unitOfWork.Schedules.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Horario", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
