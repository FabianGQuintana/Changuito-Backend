using ChanguitoApp.Application.DTOs.CustomCategory;
using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="CustomCategory"/> y sus DTOs.
    /// </summary>
    public static class CustomCategoryMapper
    {
        /// <summary>Proyecta una entidad a su DTO de respuesta (Products solo si la navegación está cargada).</summary>
        public static CustomCategoryResponseDto ToDto(this CustomCategory entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new CustomCategoryResponseDto
            {
                Id = entity.Id,
                Name = entity.Name,
                UserId = entity.UserId,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt,
                Products = MapProducts(entity.Products)
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<CustomCategoryResponseDto> ToDtoList(this IEnumerable<CustomCategory> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>
        /// Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).
        /// UserId lo asigna el servicio: CreateCustomCategoryDto no lo trae.
        /// </summary>
        public static CustomCategory ToEntity(this CreateCustomCategoryDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new CustomCategory
            {
                Name = dto.Name
            };
        }

        /// <summary>Aplica los cambios del DTO sobre una entidad existente. No toca UserId.</summary>
        public static void ApplyUpdate(this CustomCategory entity, UpdateCustomCategoryDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Name = dto.Name;
        }

        // La navegación es ICollection<ProductCustomCategory> (entidad join):
        // el DTO expone los Productos asociados, descartando las filas sin producto cargado.
        private static List<ProductResponseDto> MapProducts(ICollection<ProductCustomCategory>? products)
        {
            if (products is null)
            {
                return new List<ProductResponseDto>();
            }

            return products
                .Where(pc => pc.Product is not null)
                .Select(pc => pc.Product!.ToDto())
                .ToList();
        }
    }
}
