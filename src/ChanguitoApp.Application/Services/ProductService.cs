using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Application.Import;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Productos del catálogo. Lectura libre, escritura y categorización masiva solo Admin.
    /// </summary>
    public class ProductService : IProductService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateProductDto> _createValidator;
        private readonly IValidator<UpdateProductDto> _updateValidator;
        private readonly IValidator<BulkCategorizeProductsDto> _bulkValidator;
        private readonly ICurrentUserService _currentUser;
        private readonly IProductAutoCategorizer _autoCategorizer;
        private readonly ImportOptions _importOptions;

        public ProductService(
            IUnitOfWork unitOfWork,
            IValidator<CreateProductDto> createValidator,
            IValidator<UpdateProductDto> updateValidator,
            IValidator<BulkCategorizeProductsDto> bulkValidator,
            ICurrentUserService currentUser,
            IProductAutoCategorizer autoCategorizer,
            IOptions<ImportOptions> importOptions)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _bulkValidator = bulkValidator;
            _currentUser = currentUser;
            _autoCategorizer = autoCategorizer;
            _importOptions = importOptions.Value;
        }

        public async Task<ProductResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var product = await _unitOfWork.Products.GetByIdWithCategoryAsync(id, ct)
                ?? throw NotFoundException.For("Producto", id);

            return product.ToDto();
        }

        public async Task<List<ProductResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            return await _unitOfWork.Products.SelectAsync(ProductMapper.ToDtoExpression, null, ct);
        }

        public async Task<List<ProductResponseDto>> GetAllAsync(ProductQueryDto query, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(query);

            var categoryId = query.CategoryId;
            if (query.UncategorizedOnly)
            {
                var uncategorizedId = await FindUncategorizedIdAsync(ct);

                // Sin la categoría "Sin categorizar", o pedida junto con otra categoría distinta: no hay resultados
                if (uncategorizedId is null || (categoryId.HasValue && categoryId != uncategorizedId))
                {
                    return new List<ProductResponseDto>();
                }

                categoryId = uncategorizedId;
            }

            var filter = new ProductFilter
            {
                Search = query.Search,
                Brand = query.Brand,
                CategoryId = categoryId
            };

            return await _unitOfWork.Products.SearchProjectedAsync(filter, ProductMapper.ToDtoExpression, ct);
        }

        public async Task<BulkCategorizeResultDto> BulkCategorizeAsync(
            BulkCategorizeProductsDto dto,
            CancellationToken ct = default)
        {
            var adminId = _currentUser.EnsureAdmin();
            await _bulkValidator.ValidateRequestAsync(dto, ct);

            var category = await _unitOfWork.Categories.GetByIdAsync(dto.CategoryId, ct)
                ?? throw new NotFoundException("La categoría indicada no existe.");

            var result = new BulkCategorizeResultDto
            {
                DryRun = dto.DryRun,
                CategoryId = category.Id,
                CategoryName = category.Name
            };

            Guid? sourceCategoryId = null;
            if (dto.OnlyUncategorized)
            {
                sourceCategoryId = await FindUncategorizedIdAsync(ct);
                if (sourceCategoryId is null)
                {
                    return result; // No existe "Sin categorizar": no hay nada que mover
                }
            }

            var filter = new ProductFilter
            {
                Ids = dto.ProductIds is { Count: > 0 } ? dto.ProductIds.Distinct().ToList() : null,
                Search = dto.NameContains,
                Brand = dto.Brand,
                CategoryId = sourceCategoryId
            };

            result.Matched = await _unitOfWork.Products.CountAsync(filter, ct);

            if (!dto.DryRun && result.Matched > 0)
            {
                // Los que ya estaban en la categoría destino no se cuentan como actualizados
                result.Updated = await _unitOfWork.Products.UpdateCategoryAsync(
                    filter, category.Id, adminId.ToString(), ct);
            }

            return result;
        }

        public async Task<AutoCategorizeResultDto> AutoCategorizeAsync(bool dryRun, CancellationToken ct = default)
        {
            var adminId = _currentUser.EnsureAdmin();
            return await _autoCategorizer.RunAsync(dryRun, adminId.ToString(), ct);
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

        private async Task<Guid?> FindUncategorizedIdAsync(CancellationToken ct)
        {
            var category = await _unitOfWork.Categories.GetByNameAsync(_importOptions.UncategorizedCategoryName, ct);
            return category?.Id;
        }
    }
}
