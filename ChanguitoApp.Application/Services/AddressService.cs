using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Address;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Direcciones de comercios. Lectura autenticada, escritura solo Admin.
    /// </summary>
    public class AddressService : IAddressService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateAddressDto> _createValidator;
        private readonly IValidator<UpdateAddressDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public AddressService(
            IUnitOfWork unitOfWork,
            IValidator<CreateAddressDto> createValidator,
            IValidator<UpdateAddressDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<AddressResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var address = await _unitOfWork.Addresses.GetByIdWithRetailAsync(id, ct)
                ?? throw NotFoundException.For("Dirección", id);

            return address.ToDto();
        }

        public async Task<List<AddressResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var addresses = await _unitOfWork.Addresses.GetAllWithRetailAsync(ct);
            return addresses.ToDtoList();
        }

        public async Task<AddressResponseDto> CreateAsync(CreateAddressDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _createValidator.ValidateRequestAsync(dto, ct);

            var retail = await _unitOfWork.Retails.GetByIdAsync(dto.RetailId, ct)
                ?? throw new NotFoundException("El comercio indicado no existe.");

            if (await _unitOfWork.Addresses.ExistsForRetailAsync(
                    dto.RetailId, dto.StreetName, dto.RetailNumberStreet, null, ct))
            {
                throw new ConflictException("El comercio ya tiene una dirección en esa calle y altura.");
            }

            var address = dto.ToEntity();
            address.Retail = retail;

            await _unitOfWork.Addresses.AddAsync(address, ct);
            await _unitOfWork.SaveAsync(ct);

            return address.ToDto();
        }

        public async Task<AddressResponseDto> UpdateAsync(Guid id, UpdateAddressDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var address = await _unitOfWork.Addresses.GetByIdWithRetailAsync(id, ct)
                ?? throw NotFoundException.For("Dirección", id);

            if (await _unitOfWork.Addresses.ExistsForRetailAsync(
                    address.RetailId, dto.StreetName, dto.RetailNumberStreet, id, ct))
            {
                throw new ConflictException("El comercio ya tiene otra dirección en esa calle y altura.");
            }

            address.ApplyUpdate(dto);
            _unitOfWork.Addresses.Update(address);
            await _unitOfWork.SaveAsync(ct);

            return address.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            _ = await _unitOfWork.Addresses.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Dirección", id);

            var deleted = await _unitOfWork.Addresses.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Dirección", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
