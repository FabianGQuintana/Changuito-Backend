using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Price;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Precios de productos por comercio. El flujo normal agrega un precio nuevo
    /// (historial); Update queda disponible para correcciones administradas.
    /// </summary>
    public class PriceService : IPriceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreatePriceDto> _createValidator;
        private readonly IValidator<UpdatePriceDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public PriceService(
            IUnitOfWork unitOfWork,
            IValidator<CreatePriceDto> createValidator,
            IValidator<UpdatePriceDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<PriceResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var price = await _unitOfWork.Prices.GetByIdWithDetailsAsync(id, ct)
                ?? throw NotFoundException.For("Precio", id);

            return price.ToDto();
        }

        public async Task<List<PriceResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            return await _unitOfWork.Prices.SelectAsync(PriceMapper.ToDtoExpression, null, ct);
        }

        public async Task<PriceResponseDto> CreateAsync(CreatePriceDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _createValidator.ValidateRequestAsync(dto, ct);

            var product = await _unitOfWork.Products.GetByIdAsync(dto.ProductId, ct)
                ?? throw new NotFoundException("El producto indicado no existe.");

            var retail = await _unitOfWork.Retails.GetByIdAsync(dto.RetailId, ct)
                ?? throw new NotFoundException("El comercio indicado no existe.");

            var price = dto.ToEntity();
            price.Product = product;
            price.Retail = retail;

            await _unitOfWork.Prices.AddAsync(price, ct);
            await _unitOfWork.SaveAsync(ct);

            return price.ToDto();
        }

        public async Task<PriceResponseDto> UpdateAsync(Guid id, UpdatePriceDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var price = await _unitOfWork.Prices.GetByIdWithDetailsAsync(id, ct)
                ?? throw NotFoundException.For("Precio", id);

            price.ApplyUpdate(dto);
            _unitOfWork.Prices.Update(price);
            await _unitOfWork.SaveAsync(ct);

            return price.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            _ = await _unitOfWork.Prices.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Precio", id);

            var deleted = await _unitOfWork.Prices.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Precio", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
