using ChanguitoApp.Application.DTOs.Review;
using ChanguitoApp.Domain.Entities;
using System.Linq.Expressions;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="Review"/> y sus DTOs.
    /// </summary>
    public static class ReviewMapper
    {
        /// <summary>
        /// Proyección usable con <c>.Select(ReviewMapper.ToDtoExpression)</c> en listados:
        /// resuelve UserName y RetailName sin Includes.
        /// </summary>
        public static readonly Expression<Func<Review, ReviewResponseDto>> ToDtoExpression =
            r => new ReviewResponseDto
            {
                Id = r.Id,
                Score = r.Score,
                Commentary = r.Commentary,
                UserId = r.UserId,
                UserName = r.User == null ? (string?)null : r.User.Name,
                RetailId = r.RetailId,
                RetailName = r.Retail == null ? (string?)null : r.Retail.Name,
                CreatedAt = r.CreatedAt,
                LastModifiedAt = r.LastModifiedAt
            };

        /// <summary>Proyecta una entidad a su DTO de respuesta (nombres solo si las navegaciones están cargadas).</summary>
        public static ReviewResponseDto ToDto(this Review entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new ReviewResponseDto
            {
                Id = entity.Id,
                Score = entity.Score,
                Commentary = entity.Commentary,
                UserId = entity.UserId,
                UserName = entity.User?.Name,
                RetailId = entity.RetailId,
                RetailName = entity.Retail?.Name,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<ReviewResponseDto> ToDtoList(this IEnumerable<Review> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>
        /// Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).
        /// UserId lo asigna el servicio: CreateReviewDto no lo trae.
        /// </summary>
        public static Review ToEntity(this CreateReviewDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new Review
            {
                Score = dto.Score,
                Commentary = dto.Commentary,
                RetailId = dto.RetailId
            };
        }

        /// <summary>
        /// Aplica los cambios del DTO sobre una entidad existente.
        /// No toca UserId, RetailId ni la auditoría.
        /// </summary>
        public static void ApplyUpdate(this Review entity, UpdateReviewDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Score = dto.Score;
            entity.Commentary = dto.Commentary;
        }
    }
}
