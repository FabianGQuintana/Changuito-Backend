using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using FluentValidation;
using AppValidationException = ChanguitoApp.Application.Common.Exceptions.ValidationException;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Reportes de precios. El usuario crea reportes (siempre Pending) y solo Admin
    /// puede resolverlos (aprobar o rechazar). Al aprobar, se inserta un nuevo Price
    /// en el historial dentro de la misma transacción (RF-28, RF-35).
    /// </summary>
    public class ReportService : IReportService
    {
        public const string AcceptedSuggestionSource = "AcceptedSuggestion";

        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateReportDto> _createValidator;
        private readonly IValidator<UpdateReportDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;
        private readonly TimeProvider _timeProvider;

        public ReportService(
            IUnitOfWork unitOfWork,
            IValidator<CreateReportDto> createValidator,
            IValidator<UpdateReportDto> updateValidator,
            ICurrentUserService currentUser,
            TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
        }

        public async Task<ReportResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var report = await _unitOfWork.Reports.GetByIdWithDetailsAsync(id, ct)
                ?? throw NotFoundException.For("Reporte", id);

            _currentUser.EnsureOwnerOrAdmin(report.UserId);
            return report.ToDto();
        }

        public async Task<List<ReportResponseDto>> GetAllAsync(
            StatusReport? status = null,
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();

            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            IEnumerable<Report> reports;

            if (_currentUser.IsAdmin())
            {
                if (status.HasValue)
                {
                    if (!Enum.IsDefined(status.Value))
                        throw new AppValidationException("status", "El estado del reporte no es válido.");

                    reports = await _unitOfWork.Reports.GetByStatusAsync(status.Value, ct);
                }
                else
                {
                    reports = await _unitOfWork.Reports.GetAllAsync(ct);
                }
            }
            else
            {
                reports = await _unitOfWork.Reports.GetByUserAsync(userId, ct);

                if (status.HasValue)
                {
                    if (!Enum.IsDefined(status.Value))
                        throw new AppValidationException("status", "El estado del reporte no es válido.");

                    reports = reports.Where(r => r.Status == status.Value).ToList();
                }
            }

            return reports
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToDtoList();
        }

        public async Task<List<ReportResponseDto>> GetPendingAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            var pending = await _unitOfWork.Reports.GetByStatusAsync(StatusReport.Pending, ct);
            return pending.ToDtoList();
        }

        public async Task<List<ReportResponseDto>> GetHistoryAsync(
            StatusReport? status = null,
            CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            if (status.HasValue)
            {
                if (!Enum.IsDefined(status.Value))
                {
                    throw new AppValidationException("status", "El estado del reporte no es válido.");
                }

                if (status.Value == StatusReport.Pending)
                {
                    throw new AppValidationException(
                        "status",
                        "Para consultar reportes pendientes utilice el endpoint /api/reports/pending.");
                }
            }

            var history = await _unitOfWork.Reports.GetResolutionHistoryAsync(status, ct);
            return history.ToDtoList();
        }

        public async Task<ReportResponseDto> CreateAsync(CreateReportDto dto, CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();
            await _createValidator.ValidateRequestAsync(dto, ct);

            var price = await _unitOfWork.Prices.GetByIdAsync(dto.PriceId, ct)
                ?? throw new NotFoundException("El precio reportado no existe.");

            // RF-XX: Validar que el usuario no tenga ya un reporte Pendiente para ese precio
            var existingPending = await _unitOfWork.Reports.ExistsAsync(
                r => r.UserId == userId && r.PriceId == dto.PriceId && r.Status == StatusReport.Pending,
                ct);

            if (existingPending)
            {
                throw new ConflictException($"El usuario ya tiene un reporte Pendiente para el precio ID {dto.PriceId}. " +
                    "Resolvé el reporte actual (aprobar o rechazar) antes de crear uno nuevo.");
            }

            var report = dto.ToEntity();
            report.UserId = userId;
            report.Price = price;

            await _unitOfWork.Reports.AddAsync(report, ct);
            await _unitOfWork.SaveAsync(ct);

            return report.ToDto();
        }

        public async Task<ReportResponseDto> UpdateAsync(Guid id, UpdateReportDto dto, CancellationToken ct = default)
        {
            var adminId = _currentUser.EnsureAdmin();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var report = await _unitOfWork.Reports.GetByIdWithDetailsAsync(id, ct)
                ?? throw NotFoundException.For("Reporte", id);

            if (!report.IsPending)
            {
                throw new ConflictException($"El reporte ya fue resuelto con estado '{report.Status}'.");
            }

            var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
            var resolutionNote = !string.IsNullOrWhiteSpace(dto.ResolutionNote)
                ? dto.ResolutionNote.Trim()
                : dto.Description?.Trim();

            await _unitOfWork.BeginTransactionAsync(ct);
            try
            {
                Guid? generatedPriceId = null;

                if (dto.Status == StatusReport.Aprove)
                {
                    if (report.Price is null)
                    {
                        throw new NotFoundException("El precio reportado ya no existe.");
                    }

                    // RF-28 / RF-35: al aprobar un reporte se inserta un nuevo Price inmutable en el historial.
                    var newPrice = new Price
                    {
                        Value = report.NewValue,
                        Source = AcceptedSuggestionSource,
                        Quantity = report.Price.Quantity,
                        RetailId = report.Price.RetailId,
                        ProductId = report.Price.ProductId,
                        CreatedBy = adminId.ToString()
                    };

                    await _unitOfWork.Prices.AddAsync(newPrice, ct);
                    generatedPriceId = newPrice.Id;
                    report.GeneratedPrice = newPrice;
                }

                report.Resolve(dto.Status, adminId, utcNow, resolutionNote, generatedPriceId);
                report.MarkAsModified(adminId.ToString());
                _unitOfWork.Reports.Update(report);

                await _unitOfWork.CommitTransactionAsync(ct);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                throw;
            }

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
