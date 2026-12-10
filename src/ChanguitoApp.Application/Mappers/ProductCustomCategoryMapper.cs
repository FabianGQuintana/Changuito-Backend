using ChanguitoApp.Application.DTOs.ProductCustomCategory;
using ChanguitoApp.Domain.Entities;
using System.Linq.Expressions;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="ProductCustomCategory"/> y sus DTOs.
    /// No tiene ApplyUpdate porque no existe UpdateProductCustomCategoryDto.
    /// </summary>
    public static class ProductCustomCategoryMapper
    {
        /// <summary>
        /// Proyección usable con <c>.Select(ProductCustomCategoryMapper.ToDtoExpression)</c> en listados:
        /// resuelve los nombres de categoría y producto sin Include.
        /// </summary>
        public static readonly Expression<Func<ProductCustomCategory, ProductCustomCategoryResponseDto>> ToDtoExpression =
            pc => new ProductCustomCategoryResponseDto
            {
                Id = pc.Id,
                CustomCategoryId = pc.CustomCategoryId,
                CustomCategoryName = pc.CustomCategory == null ? (string?)null : pc.CustomCategory.Name,
                ProductId = pc.ProductId,
                ProductName = pc.Product == null ? (string?)null : pc.Product.Name,
                ProductBrand = pc.Product == null ? (string?)null : pc.Product.Brand,
                CreatedAt = pc.CreatedAt,
                LastModifiedAt = pc.LastModifiedAt
            };

        /// <summary>Proyecta una entidad a su DTO de respuesta (nombres solo si las navegaciones están cargadas).</summary>
        public static ProductCustomCategoryResponseDto ToDto(this ProductCustomCategory entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new ProductCustomCategoryResponseDto
            {
                Id = entity.Id,
                CustomCategoryId = entity.CustomCategoryId,
                CustomCategoryName = entity.CustomCategory?.Name,
                ProductId = entity.ProductId,
                ProductName = entity.Product?.Name,
                ProductBrand = entity.Product?.Brand,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<ProductCustomCategoryResponseDto> ToDtoList(this IEnumerable<ProductCustomCategory> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>
        /// Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).
        /// </summary>
        public static ProductCustomCategory ToEntity(this CreateProductCustomCategoryDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new ProductCustomCategory
            {
                CustomCategoryId = dto.CustomCategoryId,
                ProductId = dto.ProductId
            };
        }
    }
}
