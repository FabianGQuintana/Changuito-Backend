using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.ShoppingListItem;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Ítems de una lista de compras. La pertenencia se valida por la lista padre.
    /// Si el producto ya está en la lista, se suma la cantidad (regla del repositorio).
    /// </summary>
    public class ShoppingListItemService : IShoppingListItemService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateShoppingListItemDto> _createValidator;
        private readonly IValidator<UpdateShoppingListItemDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public ShoppingListItemService(
            IUnitOfWork unitOfWork,
            IValidator<CreateShoppingListItemDto> createValidator,
            IValidator<UpdateShoppingListItemDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<ShoppingListItemResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var item = await _unitOfWork.ShoppingListItems.GetByIdWithProductAsync(id, ct)
                ?? throw NotFoundException.For("Ítem de lista", id);

            var list = await GetOwnedListAsync(item.ShoppingListId, ct);
            _currentUser.EnsureOwnerOrAdmin(list.UserId);

            return item.ToDto();
        }

        public async Task<List<ShoppingListItemResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            var items = await _unitOfWork.ShoppingListItems.GetAllAsync(ct);
            return items.ToDtoList();
        }

        public async Task<List<ShoppingListItemResponseDto>> GetByListAsync(Guid shoppingListId, CancellationToken ct = default)
        {
            var list = await GetOwnedListAsync(shoppingListId, ct);
            _currentUser.EnsureOwnerOrAdmin(list.UserId);

            var items = await _unitOfWork.ShoppingListItems.GetByListAsync(shoppingListId, ct);
            return items.ToDtoList();
        }

        public async Task<ShoppingListItemResponseDto> CreateAsync(CreateShoppingListItemDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();
            await _createValidator.ValidateRequestAsync(dto, ct);

            var list = await GetOwnedListAsync(dto.ShoppingListId, ct);
            _currentUser.EnsureOwnerOrAdmin(list.UserId);

            var product = await _unitOfWork.Products.GetByIdAsync(dto.ProductId, ct)
                ?? throw new NotFoundException("El producto indicado no existe.");

            var existing = await _unitOfWork.ShoppingListItems
                .GetByListAndProductAsync(dto.ShoppingListId, dto.ProductId, ct);

            if (existing is not null)
            {
                existing.Amount += dto.Amount;
                existing.Product = product;

                _unitOfWork.ShoppingListItems.Update(existing);
                await _unitOfWork.SaveAsync(ct);

                return existing.ToDto();
            }

            var item = dto.ToEntity();
            item.Product = product;

            await _unitOfWork.ShoppingListItems.AddAsync(item, ct);
            await _unitOfWork.SaveAsync(ct);

            return item.ToDto();
        }

        public async Task<ShoppingListItemResponseDto> UpdateAsync(
            Guid id,
            UpdateShoppingListItemDto dto,
            CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var item = await _unitOfWork.ShoppingListItems.GetByIdWithProductAsync(id, ct)
                ?? throw NotFoundException.For("Ítem de lista", id);

            var list = await GetOwnedListAsync(item.ShoppingListId, ct);
            _currentUser.EnsureOwnerOrAdmin(list.UserId);

            item.ApplyUpdate(dto);
            _unitOfWork.ShoppingListItems.Update(item);
            await _unitOfWork.SaveAsync(ct);

            return item.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var item = await _unitOfWork.ShoppingListItems.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Ítem de lista", id);

            var list = await GetOwnedListAsync(item.ShoppingListId, ct);
            _currentUser.EnsureOwnerOrAdmin(list.UserId);

            var deleted = await _unitOfWork.ShoppingListItems.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Ítem de lista", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }

        private async Task<ShoppingList> GetOwnedListAsync(Guid shoppingListId, CancellationToken ct)
            => await _unitOfWork.ShoppingLists.GetByIdAsync(shoppingListId, ct)
                ?? throw new NotFoundException("La lista de compras indicada no existe.");
    }
}
