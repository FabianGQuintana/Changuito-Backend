using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.CustomCategory;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Categorías personalizadas. Cada usuario gestiona las suyas; Admin puede ver y gestionar todas.
    /// </summary>
    public class CustomCategoryService : ICustomCategoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateCustomCategoryDto> _createValidator;
        private readonly IValidator<UpdateCustomCategoryDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public CustomCategoryService(
            IUnitOfWork unitOfWork,
            IValidator<CreateCustomCategoryDto> createValidator,
            IValidator<UpdateCustomCategoryDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<CustomCategoryResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var category = await _unitOfWork.CustomCategories.GetByIdWithProductsAsync(id, ct)
                ?? throw NotFoundException.For("Categoría personalizada", id);

            _currentUser.EnsureOwnerOrAdmin(category.UserId);
            return category.ToDto();
        }

        public async Task<List<CustomCategoryResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();

            if (_currentUser.IsAdmin())
            {
                var all = await _unitOfWork.CustomCategories.GetAllAsync(ct);
                return all.ToDtoList();
            }

            var mine = await _unitOfWork.CustomCategories.GetByUserIdWithProductsAsync(userId, ct);
            return mine.ToDtoList();
        }

        public async Task<CustomCategoryResponseDto> CreateAsync(CreateCustomCategoryDto dto, CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();
            await _createValidator.ValidateRequestAsync(dto, ct);

            if (await _unitOfWork.CustomCategories.ExistsByNameForUserAsync(userId, dto.Name, null, ct))
            {
                throw new ConflictException("Ya tiene una categoría personalizada con ese nombre.");
            }

            var category = dto.ToEntity();
            category.UserId = userId;

            await _unitOfWork.CustomCategories.AddAsync(category, ct);
            await _unitOfWork.SaveAsync(ct);

            return category.ToDto();
        }

        public async Task<CustomCategoryResponseDto> UpdateAsync(Guid id, UpdateCustomCategoryDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var category = await _unitOfWork.CustomCategories.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Categoría personalizada", id);

            _currentUser.EnsureOwnerOrAdmin(category.UserId);

            if (await _unitOfWork.CustomCategories.ExistsByNameForUserAsync(category.UserId, dto.Name, id, ct))
            {
                throw new ConflictException("Ya tiene otra categoría personalizada con ese nombre.");
            }

            category.ApplyUpdate(dto);
            _unitOfWork.CustomCategories.Update(category);
            await _unitOfWork.SaveAsync(ct);

            return category.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var category = await _unitOfWork.CustomCategories.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Categoría personalizada", id);

            _currentUser.EnsureOwnerOrAdmin(category.UserId);

            var deleted = await _unitOfWork.CustomCategories.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Categoría personalizada", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
