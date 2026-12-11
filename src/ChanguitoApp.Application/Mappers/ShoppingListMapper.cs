using ChanguitoApp.Application.DTOs.ShoppingList;
using ChanguitoApp.Application.DTOs.ShoppingListItem;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="ShoppingList"/> y sus DTOs.
    /// </summary>
    public static class ShoppingListMapper
    {
        /// <summary>Proyecta una entidad a su DTO de respuesta (Items solo si la navegación está cargada).</summary>
        public static ShoppingListResponseDto ToDto(this ShoppingList entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new ShoppingListResponseDto
            {
                Id = entity.Id,
                NameList = entity.NameList,
                ReferencePrice = entity.ReferencePrice,
                UserId = entity.UserId,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt,
                Items = MapItems(entity.Items)
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<ShoppingListResponseDto> ToDtoList(this IEnumerable<ShoppingList> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>
        /// Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).
        /// UserId lo asigna el servicio: CreateShoppingListDto no lo trae.
        /// </summary>
        public static ShoppingList ToEntity(this CreateShoppingListDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new ShoppingList
            {
                NameList = dto.NameList,
                ReferencePrice = dto.ReferencePrice
            };
        }

        /// <summary>Aplica los cambios del DTO sobre una entidad existente. No toca UserId ni las colecciones.</summary>
        public static void ApplyUpdate(this ShoppingList entity, UpdateShoppingListDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.NameList = dto.NameList;
            entity.ReferencePrice = dto.ReferencePrice;
        }

        private static List<ShoppingListItemResponseDto> MapItems(ICollection<ShoppingListItem>? items)
        {
            if (items is null)
            {
                return new List<ShoppingListItemResponseDto>();
            }

            return items.ToDtoList();
        }
    }
}
