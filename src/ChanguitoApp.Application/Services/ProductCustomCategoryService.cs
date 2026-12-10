using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.ProductCustomCategory;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Vínculo entre productos y categorías personalizadas.
    /// El dueño de la categoría personalizada gestiona sus productos; Admin también puede.
    /// Si el vínculo existía borrado, se restaura.
    /// </summary>
    public class ProductCustomCategoryService : IProductCustomCategoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateProductCustomCategoryDto> _createValidator;
        private readonly ICurrentUserService _currentUser;

        public ProductCustomCategoryService(
            IUnitOfWork unitOfWork,
            IValidator<CreateProductCustomCategoryDto> createValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _currentUser = currentUser;
        }

        public async Task<ProductCustomCategoryResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var link = await _unitOfWork.ProductCustomCategories.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Vínculo producto-categoría", id);

            var category = await GetCategoryOrThrowAsync(link.CustomCategoryId, ct);
            _currentUser.EnsureOwnerOrAdmin(category.UserId);

            link.CustomCategory = category;
            link.Product = await _unitOfWork.Products.GetByIdAsync(link.ProductId, ct)
                ?? throw NotFoundException.For("Producto", link.ProductId);

            return link.ToDto();
        }

        public async Task<List<ProductCustomCategoryResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            var links = await _unitOfWork.ProductCustomCategories.GetAllAsync(ct);
            return links.ToDtoList();
        }

        public async Task<List<ProductCustomCategoryResponseDto>> GetByCategoryAsync(
            Guid customCategoryId,
            CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var category = await GetCategoryOrThrowAsync(customCategoryId, ct);
            _currentUser.EnsureOwnerOrAdmin(category.UserId);

            var links = await _unitOfWork.ProductCustomCategories.GetByCategoryAsync(customCategoryId, ct);
            return links.ToDtoList();
        }

        public async Task<List<ProductCustomCategoryResponseDto>> GetByProductAsync(
            Guid productId,
            CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            var links = await _unitOfWork.ProductCustomCategories.GetByProductAsync(productId, ct);
            return links.ToDtoList();
        }

        public async Task<ProductCustomCategoryResponseDto> CreateAsync(
            CreateProductCustomCategoryDto dto,
            CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();
            await _createValidator.ValidateRequestAsync(dto, ct);

            var category = await GetCategoryOrThrowAsync(dto.CustomCategoryId, ct);
            _currentUser.EnsureOwnerOrAdmin(category.UserId);

            var product = await _unitOfWork.Products.GetByIdAsync(dto.ProductId, ct)
                ?? throw new NotFoundException("El producto indicado no existe.");

            var existing = await _unitOfWork.ProductCustomCategories
                .GetLinkIncludingDeletedAsync(dto.CustomCategoryId, dto.ProductId, ct);

            if (existing is not null)
            {
                if (!existing.IsDeleted)
                {
                    throw new ConflictException("El producto ya pertenece a esta categoría personalizada.");
                }

                existing.Restore();
                existing.CustomCategory = category;
                existing.Product = product;

                _unitOfWork.ProductCustomCategories.Update(existing);
                await _unitOfWork.SaveAsync(ct);

                return existing.ToDto();
            }

            var link = dto.ToEntity();
            link.CustomCategory = category;
            link.Product = product;

            await _unitOfWork.ProductCustomCategories.AddAsync(link, ct);
            await _unitOfWork.SaveAsync(ct);

            return link.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var link = await _unitOfWork.ProductCustomCategories.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Vínculo producto-categoría", id);

            var category = await GetCategoryOrThrowAsync(link.CustomCategoryId, ct);
            _currentUser.EnsureOwnerOrAdmin(category.UserId);

            var deleted = await _unitOfWork.ProductCustomCategories.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Vínculo producto-categoría", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }

        private async Task<Domain.Entities.CustomCategory> GetCategoryOrThrowAsync(Guid id, CancellationToken ct)
            => await _unitOfWork.CustomCategories.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Categoría personalizada", id);
    }
}
