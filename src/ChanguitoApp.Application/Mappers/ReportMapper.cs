using System.Linq.Expressions;
using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="Report"/> y sus DTOs.
    /// </summary>
    public static class ReportMapper
    {
        /// <summary>
        /// Proyección usable con <c>.Select(ReportMapper.ToDtoExpression)</c> en listados:
        /// resuelve UserName, valor actual, producto, comercio y datos de resolución sin Includes manuales.
        /// </summary>
        public static readonly Expression<Func<Report, ReportResponseDto>> ToDtoExpression =
            r => new ReportResponseDto
            {
                Id = r.Id,
                Status = r.Status,
                Description = r.Description,
                NewValue = r.NewValue,
                UserId = r.UserId,
                UserName = r.User == null ? (string?)null : r.User.Name,
                PriceId = r.PriceId,
                CurrentPriceValue = r.Price == null ? (decimal?)null : r.Price.Value,
                ProductId = r.Price == null ? (Guid?)null : r.Price.ProductId,
                ProductName = r.Price == null || r.Price.Product == null ? (string?)null : r.Price.Product.Name,
                RetailId = r.Price == null ? (Guid?)null : r.Price.RetailId,
                RetailName = r.Price == null || r.Price.Retail == null ? (string?)null : r.Price.Retail.Name,
                ResolvedAtUtc = r.ResolvedAtUtc,
                ResolvedByUserId = r.ResolvedByUserId,
                ResolvedByUserName = r.ResolvedByUser == null ? (string?)null : r.ResolvedByUser.Name,
                ResolutionNote = r.ResolutionNote,
                GeneratedPriceId = r.GeneratedPriceId,
                CreatedAt = r.CreatedAt,
                LastModifiedAt = r.LastModifiedAt
            };

        /// <summary>Proyecta una entidad a su DTO de respuesta (resúmenes solo si las navegaciones están cargadas).</summary>
        public static ReportResponseDto ToDto(this Report entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new ReportResponseDto
            {
                Id = entity.Id,
                Status = entity.Status,
                Description = entity.Description,
                NewValue = entity.NewValue,
                UserId = entity.UserId,
                UserName = entity.User?.Name,
                PriceId = entity.PriceId,
                CurrentPriceValue = entity.Price?.Value,
                ProductId = entity.Price?.ProductId,
                ProductName = entity.Price?.Product?.Name,
                RetailId = entity.Price?.RetailId,
                RetailName = entity.Price?.Retail?.Name,
                ResolvedAtUtc = entity.ResolvedAtUtc,
                ResolvedByUserId = entity.ResolvedByUserId,
                ResolvedByUserName = entity.ResolvedByUser?.Name,
                ResolutionNote = entity.ResolutionNote,
                GeneratedPriceId = entity.GeneratedPriceId,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<ReportResponseDto> ToDtoList(this IEnumerable<Report> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>
        /// Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).
        /// Status no viene en CreateReportDto: se crea como Pending y lo cambia el flujo
        /// de aprobación vía UpdateReportDto. UserId lo asigna el servicio.
        /// </summary>
        public static Report ToEntity(this CreateReportDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new Report
            {
                Status = StatusReport.Pending,
                Description = dto.Description,
                NewValue = dto.NewValue,
                PriceId = dto.PriceId
            };
        }

        /// <summary>
        /// Aplica los cambios del DTO sobre una entidad existente.
        /// NewValue no es editable (UpdateReportDto no lo incluye); tampoco UserId ni PriceId.
        /// </summary>
        public static void ApplyUpdate(this Report entity, UpdateReportDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Status = dto.Status;
            entity.Description = dto.Description;
            if (dto.ResolutionNote is not null)
            {
                entity.ResolutionNote = dto.ResolutionNote;
            }
        }
    }
}
