using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Domain.Entities;
using System.Linq.Expressions;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="Product"/> y sus DTOs.
    /// </summary>
    public static class ProductMapper
    {
        /// <summary>
        /// Proyección usable con <c>.Select(ProductMapper.ToDtoExpression)</c> en listados:
        /// resuelve CategoryName sin hacer Include de la categoría.
        /// </summary>
        public static readonly Expression<Func<Product, ProductResponseDto>> ToDtoExpression =
            p => new ProductResponseDto
            {
                Id = p.Id,
                Name = p.Name,
                Brand = p.Brand,
                UnitOfMeasurement = p.UnitOfMeasurement,
                Image = p.Image,
                Description = p.Description,
                CategoryId = p.CategoryId,
                CategoryName = p.Category == null ? (string?)null : p.Category.Name,
                CreatedAt = p.CreatedAt,
                LastModifiedAt = p.LastModifiedAt
            };

        /// <summary>Proyecta una entidad a su DTO de respuesta (CategoryName solo si la navegación está cargada).</summary>
        public static ProductResponseDto ToDto(this Product entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new ProductResponseDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Brand = entity.Brand,
                UnitOfMeasurement = entity.UnitOfMeasurement,
                Image = entity.Image,
                Description = entity.Description,
                CategoryId = entity.CategoryId,
                CategoryName = entity.Category?.Name,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<ProductResponseDto> ToDtoList(this IEnumerable<Product> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).</summary>
        public static Product ToEntity(this CreateProductDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new Product
            {
                Name = dto.Name,
                Brand = dto.Brand,
                UnitOfMeasurement = dto.UnitOfMeasurement,
                Image = dto.Image,
                Description = dto.Description,
                CategoryId = dto.CategoryId
            };
        }

        /// <summary>
        /// Aplica los cambios del DTO sobre una entidad existente.
        /// CategoryId es editable (reasignar la categoría); Id y auditoría no se tocan.
        /// </summary>
        public static void ApplyUpdate(this Product entity, UpdateProductDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Name = dto.Name;
            entity.Brand = dto.Brand;
            entity.UnitOfMeasurement = dto.UnitOfMeasurement;
            entity.Image = dto.Image;
            entity.Description = dto.Description;
            entity.CategoryId = dto.CategoryId;
        }
    }
}
