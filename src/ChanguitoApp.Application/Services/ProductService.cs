using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Productos del catálogo. Lectura autenticada, escritura solo Admin.
    /// </summary>
    public class ProductService : IProductService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateProductDto> _createValidator;
        private readonly IValidator<UpdateProductDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public ProductService(
            IUnitOfWork unitOfWork,
            IValidator<CreateProductDto> createValidator,
            IValidator<UpdateProductDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<ProductResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var product = await _unitOfWork.Products.GetByIdWithCategoryAsync(id, ct)
                ?? throw NotFoundException.For("Producto", id);

            return product.ToDto();
        }

        public async Task<List<ProductResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            return await _unitOfWork.Products.SelectAsync(ProductMapper.ToDtoExpression, null, ct);
        }

        public async Task<ProductResponseDto> CreateAsync(CreateProductDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _createValidator.ValidateRequestAsync(dto, ct);

            var category = await _unitOfWork.Categories.GetByIdAsync(dto.CategoryId, ct)
                ?? throw new NotFoundException("La categoría indicada no existe.");

            if (await _unitOfWork.Products.ExistsByNameAndBrandAsync(dto.Name, dto.Brand, null, ct))
            {
                throw new ConflictException("Ya existe un producto con ese nombre y marca.");
            }

            var product = dto.ToEntity();
            product.Category = category;

            await _unitOfWork.Products.AddAsync(product, ct);
            await _unitOfWork.SaveAsync(ct);

            return product.ToDto();
        }

        public async Task<ProductResponseDto> UpdateAsync(Guid id, UpdateProductDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var product = await _unitOfWork.Products.GetByIdWithCategoryAsync(id, ct)
                ?? throw NotFoundException.For("Producto", id);

            if (await _unitOfWork.Products.ExistsByNameAndBrandAsync(dto.Name, dto.Brand, id, ct))
            {
                throw new ConflictException("Ya existe otro producto con ese nombre y marca.");
            }

            var category = await _unitOfWork.Categories.GetByIdAsync(dto.CategoryId, ct)
                ?? throw new NotFoundException("La categoría indicada no existe.");

            product.ApplyUpdate(dto);
            product.Category = category;

            _unitOfWork.Products.Update(product);
            await _unitOfWork.SaveAsync(ct);

            return product.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            _ = await _unitOfWork.Products.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Producto", id);

            var deleted = await _unitOfWork.Products.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Producto", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
