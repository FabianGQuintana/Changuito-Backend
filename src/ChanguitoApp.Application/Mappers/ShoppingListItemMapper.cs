using ChanguitoApp.Application.DTOs.ShoppingListItem;
using ChanguitoApp.Domain.Entities;
using System.Linq.Expressions;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="ShoppingListItem"/> y sus DTOs.
    /// </summary>
    public static class ShoppingListItemMapper
    {
        /// <summary>
        /// Proyección usable con <c>.Select(ShoppingListItemMapper.ToDtoExpression)</c> en listados:
        /// resuelve los datos del producto sin Include.
        /// </summary>
        public static readonly Expression<Func<ShoppingListItem, ShoppingListItemResponseDto>> ToDtoExpression =
            i => new ShoppingListItemResponseDto
            {
                Id = i.Id,
                ShoppingListId = i.ShoppingListId,
                ProductId = i.ProductId,
                ProductName = i.Product == null ? (string?)null : i.Product.Name,
                ProductBrand = i.Product == null ? (string?)null : i.Product.Brand,
                UnitOfMeasurement = i.Product == null ? (string?)null : i.Product.UnitOfMeasurement,
                Amount = i.Amount,
                CreatedAt = i.CreatedAt,
                LastModifiedAt = i.LastModifiedAt
            };

        /// <summary>Proyecta una entidad a su DTO de respuesta (datos del producto solo si la navegación está cargada).</summary>
        public static ShoppingListItemResponseDto ToDto(this ShoppingListItem entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new ShoppingListItemResponseDto
            {
                Id = entity.Id,
                ShoppingListId = entity.ShoppingListId,
                ProductId = entity.ProductId,
                ProductName = entity.Product?.Name,
                ProductBrand = entity.Product?.Brand,
                UnitOfMeasurement = entity.Product?.UnitOfMeasurement,
                Amount = entity.Amount,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<ShoppingListItemResponseDto> ToDtoList(this IEnumerable<ShoppingListItem> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).</summary>
        public static ShoppingListItem ToEntity(this CreateShoppingListItemDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new ShoppingListItem
            {
                ShoppingListId = dto.ShoppingListId,
                ProductId = dto.ProductId,
                Amount = dto.Amount
            };
        }

        /// <summary>
        /// Aplica los cambios del DTO sobre una entidad existente.
        /// No toca ShoppingListId, ProductId ni la auditoría.
        /// </summary>
        public static void ApplyUpdate(this ShoppingListItem entity, UpdateShoppingListItemDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Amount = dto.Amount;
        }
    }
}
