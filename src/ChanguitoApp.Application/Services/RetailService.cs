using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Retail;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Comercios. Lectura autenticada, escritura solo Admin.
    /// </summary>
    public class RetailService : IRetailService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateRetailDto> _createValidator;
        private readonly IValidator<UpdateRetailDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public RetailService(
            IUnitOfWork unitOfWork,
            IValidator<CreateRetailDto> createValidator,
            IValidator<UpdateRetailDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<RetailResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var retail = await _unitOfWork.Retails.GetByIdWithDetailsAsync(id, ct)
                ?? throw NotFoundException.For("Comercio", id);

            return retail.ToDto();
        }

        public async Task<List<RetailResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var retails = await _unitOfWork.Retails.GetAllWithSchedulesAsync(ct);
            return retails.ToDtoList();
        }

        public async Task<List<RetailMapDto>> GetMapAsync(string? chain, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var addresses = await _unitOfWork.Addresses.GetAllWithRetailAsync(ct);
            var result = new List<RetailMapDto>();

            foreach (var address in addresses)
            {
                if (address.Retail is null || address.Retail.IsDeleted) continue;
                if (!string.IsNullOrWhiteSpace(chain)
                    && !string.Equals(address.Retail.Chain, chain, StringComparison.OrdinalIgnoreCase)) continue;

                // Sin coordenadas válidas no se puede dibujar el marcador
                if (!double.TryParse(address.Latitude, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out var lat)
                    || !double.TryParse(address.Longitude, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out var lon))
                    continue;

                result.Add(new RetailMapDto
                {
                    RetailId = address.RetailId,
                    Name = address.Retail.Name,
                    Chain = address.Retail.Chain,
                    Zone = address.Retail.Zone,
                    URL = address.Retail.URL,
                    Latitude = lat,
                    Longitude = lon,
                    Address = $"{address.StreetName} {address.RetailNumberStreet}".Trim()
                });
            }

            return result.OrderBy(r => r.Name).ToList();
        }

        public async Task<RetailResponseDto> CreateAsync(CreateRetailDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _createValidator.ValidateRequestAsync(dto, ct);

            if (await _unitOfWork.Retails.ExistsByNameAndZoneAsync(dto.Name, dto.Zone, null, ct))
            {
                throw new ConflictException("Ya existe un comercio con ese nombre en esa zona.");
            }

            var retail = dto.ToEntity();
            await _unitOfWork.Retails.AddAsync(retail, ct);
            await _unitOfWork.SaveAsync(ct);

            return retail.ToDto();
        }

        public async Task<RetailResponseDto> UpdateAsync(Guid id, UpdateRetailDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var retail = await _unitOfWork.Retails.GetByIdWithSchedulesAsync(id, ct)
                ?? throw NotFoundException.For("Comercio", id);

            if (await _unitOfWork.Retails.ExistsByNameAndZoneAsync(dto.Name, dto.Zone, id, ct))
            {
                throw new ConflictException("Ya existe otro comercio con ese nombre en esa zona.");
            }

            retail.ApplyUpdate(dto);
            _unitOfWork.Retails.Update(retail);
            await _unitOfWork.SaveAsync(ct);

            return retail.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            _ = await _unitOfWork.Retails.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Comercio", id);

            var deleted = await _unitOfWork.Retails.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Comercio", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
