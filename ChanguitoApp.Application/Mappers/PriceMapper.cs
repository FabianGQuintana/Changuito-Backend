using ChanguitoApp.Application.DTOs.Price;
using ChanguitoApp.Domain.Entities;
using System.Linq.Expressions;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="Price"/> y sus DTOs.
    /// </summary>
    public static class PriceMapper
    {
        /// <summary>
        /// Proyección usable con <c>.Select(PriceMapper.ToDtoExpression)</c> en listados:
        /// resuelve RetailName y ProductName sin Includes.
        /// </summary>
        public static readonly Expression<Func<Price, PriceResponseDto>> ToDtoExpression =
            p => new PriceResponseDto
            {
                Id = p.Id,
                Value = p.Value,
                Source = p.Source,
                Quantity = p.Quantity,
                RetailId = p.RetailId,
                RetailName = p.Retail == null ? (string?)null : p.Retail.Name,
                ProductId = p.ProductId,
                ProductName = p.Product == null ? (string?)null : p.Product.Name,
                CreatedAt = p.CreatedAt,
                LastModifiedAt = p.LastModifiedAt
            };

        /// <summary>Proyecta una entidad a su DTO de respuesta (nombres solo si las navegaciones están cargadas).</summary>
        public static PriceResponseDto ToDto(this Price entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new PriceResponseDto
            {
                Id = entity.Id,
                Value = entity.Value,
                Source = entity.Source,
                Quantity = entity.Quantity,
                RetailId = entity.RetailId,
                RetailName = entity.Retail?.Name,
                ProductId = entity.ProductId,
                ProductName = entity.Product?.Name,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<PriceResponseDto> ToDtoList(this IEnumerable<Price> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).</summary>
        public static Price ToEntity(this CreatePriceDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new Price
            {
                Value = dto.Value,
                Source = dto.Source,
                Quantity = dto.Quantity,
                RetailId = dto.RetailId,
                ProductId = dto.ProductId
            };
        }

        /// <summary>
        /// Aplica los cambios del DTO sobre una entidad existente.
        /// RetailId y ProductId son inmutables en UpdatePriceDto: no se tocan.
        /// </summary>
        public static void ApplyUpdate(this Price entity, UpdatePriceDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Value = dto.Value;
            entity.Source = dto.Source;
            entity.Quantity = dto.Quantity;
        }
    }
}
