using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Reportes de precios. El usuario crea reportes (siempre Pending) y solo Admin
    /// puede resolverlos (aprobar o rechazar).
    /// </summary>
    public class ReportService : IReportService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateReportDto> _createValidator;
        private readonly IValidator<UpdateReportDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public ReportService(
            IUnitOfWork unitOfWork,
            IValidator<CreateReportDto> createValidator,
            IValidator<UpdateReportDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<ReportResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var report = await _unitOfWork.Reports.GetByIdWithDetailsAsync(id, ct)
                ?? throw NotFoundException.For("Reporte", id);

            _currentUser.EnsureOwnerOrAdmin(report.UserId);
            return report.ToDto();
        }

        public async Task<List<ReportResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();

            if (_currentUser.IsAdmin())
            {
                return await _unitOfWork.Reports.SelectAsync(ReportMapper.ToDtoExpression, null, ct);
            }

            var mine = await _unitOfWork.Reports.GetByUserAsync(userId, ct);
            return mine.ToDtoList();
        }

        public async Task<ReportResponseDto> CreateAsync(CreateReportDto dto, CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();
            await _createValidator.ValidateRequestAsync(dto, ct);

            var price = await _unitOfWork.Prices.GetByIdAsync(dto.PriceId, ct)
                ?? throw new NotFoundException("El precio reportado no existe.");

            var report = dto.ToEntity();
            report.UserId = userId;
            report.Price = price;

            await _unitOfWork.Reports.AddAsync(report, ct);
            await _unitOfWork.SaveAsync(ct);

            return report.ToDto();
        }

        public async Task<ReportResponseDto> UpdateAsync(Guid id, UpdateReportDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var report = await _unitOfWork.Reports.GetByIdWithDetailsAsync(id, ct)
                ?? throw NotFoundException.For("Reporte", id);

            report.ApplyUpdate(dto);
            _unitOfWork.Reports.Update(report);
            await _unitOfWork.SaveAsync(ct);

            return report.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var report = await _unitOfWork.Reports.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Reporte", id);

            _currentUser.EnsureOwnerOrAdmin(report.UserId);

            var deleted = await _unitOfWork.Reports.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Reporte", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
