using ChanguitoApp.Application.DTOs.Category;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="Category"/> y sus DTOs.
    /// </summary>
    public static class CategoryMapper
    {
        /// <summary>Proyecta una entidad a su DTO de respuesta.</summary>
        public static CategoryResponseDto ToDto(this Category entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new CategoryResponseDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Description = entity.Description,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<CategoryResponseDto> ToDtoList(this IEnumerable<Category> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).</summary>
        public static Category ToEntity(this CreateCategoryDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new Category
            {
                Name = dto.Name,
                Description = dto.Description
            };
        }

        /// <summary>Aplica los cambios del DTO sobre una entidad existente.</summary>
        public static void ApplyUpdate(this Category entity, UpdateCategoryDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Name = dto.Name;
            entity.Description = dto.Description;
        }
    }
}
