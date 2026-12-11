using ChanguitoApp.Application.DTOs.Schedule;
using ChanguitoApp.Domain.Entities;
using System.Linq.Expressions;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="Schedule"/> y sus DTOs.
    /// </summary>
    public static class ScheduleMapper
    {
        /// <summary>
        /// Proyección usable con <c>.Select(ScheduleMapper.ToDtoExpression)</c> en listados:
        /// resuelve RetailName sin hacer Include del comercio.
        /// </summary>
        public static readonly Expression<Func<Schedule, ScheduleResponseDto>> ToDtoExpression =
            s => new ScheduleResponseDto
            {
                Id = s.Id,
                Day = s.Day,
                Opening = s.Opening,
                Closing = s.Closing,
                RetailId = s.RetailId,
                RetailName = s.Retail == null ? (string?)null : s.Retail.Name,
                CreatedAt = s.CreatedAt,
                LastModifiedAt = s.LastModifiedAt
            };

        /// <summary>Proyecta una entidad a su DTO de respuesta (RetailName solo si la navegación está cargada).</summary>
        public static ScheduleResponseDto ToDto(this Schedule entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new ScheduleResponseDto
            {
                Id = entity.Id,
                Day = entity.Day,
                Opening = entity.Opening,
                Closing = entity.Closing,
                RetailId = entity.RetailId,
                RetailName = entity.Retail?.Name,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<ScheduleResponseDto> ToDtoList(this IEnumerable<Schedule> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).</summary>
        public static Schedule ToEntity(this CreateScheduleDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new Schedule
            {
                Day = dto.Day,
                Opening = dto.Opening,
                Closing = dto.Closing,
                RetailId = dto.RetailId
            };
        }

        /// <summary>
        /// Aplica los cambios del DTO sobre una entidad existente.
        /// RetailId es inmutable en UpdateScheduleDto: no se toca.
        /// </summary>
        public static void ApplyUpdate(this Schedule entity, UpdateScheduleDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Day = dto.Day;
            entity.Opening = dto.Opening;
            entity.Closing = dto.Closing;
        }
    }
}
