using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Category;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Categorías oficiales del catálogo. Lectura autenticada, escritura solo Admin.
    /// </summary>
    public class CategoryService : ICategoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateCategoryDto> _createValidator;
        private readonly IValidator<UpdateCategoryDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public CategoryService(
            IUnitOfWork unitOfWork,
            IValidator<CreateCategoryDto> createValidator,
            IValidator<UpdateCategoryDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<CategoryResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var category = await _unitOfWork.Categories.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Categoría", id);

            return category.ToDto();
        }

        public async Task<List<CategoryResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var categories = await _unitOfWork.Categories.GetAllAsync(ct);
            return categories.ToDtoList();
        }

        public async Task<CategoryResponseDto> CreateAsync(CreateCategoryDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _createValidator.ValidateRequestAsync(dto, ct);

            if (await _unitOfWork.Categories.ExistsByNameAsync(dto.Name, null, ct))
            {
                throw new ConflictException("Ya existe una categoría con ese nombre.");
            }

            var category = dto.ToEntity();
            await _unitOfWork.Categories.AddAsync(category, ct);
            await _unitOfWork.SaveAsync(ct);

            return category.ToDto();
        }

        public async Task<CategoryResponseDto> UpdateAsync(Guid id, UpdateCategoryDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var category = await _unitOfWork.Categories.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Categoría", id);

            if (await _unitOfWork.Categories.ExistsByNameAsync(dto.Name, id, ct))
            {
                throw new ConflictException("Ya existe otra categoría con ese nombre.");
            }

            category.ApplyUpdate(dto);
            _unitOfWork.Categories.Update(category);
            await _unitOfWork.SaveAsync(ct);

            return category.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            var category = await _unitOfWork.Categories.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Categoría", id);

            if (await _unitOfWork.Categories.HasActiveProductsAsync(id, ct))
            {
                throw new ConflictException("No se puede eliminar una categoría que tiene productos activos.");
            }

            var deleted = await _unitOfWork.Categories.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Categoría", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
