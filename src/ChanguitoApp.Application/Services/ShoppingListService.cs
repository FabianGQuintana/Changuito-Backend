using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.ShoppingList;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Listas de compras. Cada usuario gestiona las suyas; Admin puede gestionar todas.
    /// </summary>
    public class ShoppingListService : IShoppingListService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateShoppingListDto> _createValidator;
        private readonly IValidator<UpdateShoppingListDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public ShoppingListService(
            IUnitOfWork unitOfWork,
            IValidator<CreateShoppingListDto> createValidator,
            IValidator<UpdateShoppingListDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<ShoppingListResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var list = await _unitOfWork.ShoppingLists.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Lista de compras", id);

            _currentUser.EnsureOwnerOrAdmin(list.UserId);

            var withItems = await _unitOfWork.ShoppingLists.GetByIdWithItemsAsync(id, list.UserId, ct)
                ?? list;

            return withItems.ToDto();
        }

        public async Task<List<ShoppingListResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();

            if (_currentUser.IsAdmin())
            {
                var all = await _unitOfWork.ShoppingLists.GetAllAsync(ct);
                return all.ToDtoList();
            }

            var mine = await _unitOfWork.ShoppingLists.GetByUserAsync(userId, ct);
            return mine.ToDtoList();
        }

        public async Task<ShoppingListResponseDto> CreateAsync(CreateShoppingListDto dto, CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();
            await _createValidator.ValidateRequestAsync(dto, ct);

            if (await _unitOfWork.ShoppingLists.NameExistsForUserAsync(userId, dto.NameList, null, ct))
            {
                throw new ConflictException("Ya tiene una lista de compras con ese nombre.");
            }

            var list = dto.ToEntity();
            list.UserId = userId;

            await _unitOfWork.ShoppingLists.AddAsync(list, ct);
            await _unitOfWork.SaveAsync(ct);

            return list.ToDto();
        }

        public async Task<ShoppingListResponseDto> UpdateAsync(Guid id, UpdateShoppingListDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var list = await _unitOfWork.ShoppingLists.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Lista de compras", id);

            _currentUser.EnsureOwnerOrAdmin(list.UserId);

            if (await _unitOfWork.ShoppingLists.NameExistsForUserAsync(list.UserId, dto.NameList, id, ct))
            {
                throw new ConflictException("Ya tiene otra lista de compras con ese nombre.");
            }

            list.ApplyUpdate(dto);
            _unitOfWork.ShoppingLists.Update(list);
            await _unitOfWork.SaveAsync(ct);

            return list.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var list = await _unitOfWork.ShoppingLists.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Lista de compras", id);

            _currentUser.EnsureOwnerOrAdmin(list.UserId);

            var deleted = await _unitOfWork.ShoppingLists.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Lista de compras", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
