using ChanguitoApp.Application.DTOs.Retail;
using ChanguitoApp.Application.DTOs.Schedule;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="Retail"/> y sus DTOs.
    /// </summary>
    public static class RetailMapper
    {
        /// <summary>Proyecta una entidad a su DTO de respuesta (Schedules solo si la navegación está cargada).</summary>
        public static RetailResponseDto ToDto(this Retail entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new RetailResponseDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Zone = entity.Zone,
                DataSource = entity.DataSource,
                URL = entity.URL,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt,
                Schedules = MapSchedules(entity.Schedules)
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<RetailResponseDto> ToDtoList(this IEnumerable<Retail> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).</summary>
        public static Retail ToEntity(this CreateRetailDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new Retail
            {
                Name = dto.Name,
                Zone = dto.Zone,
                DataSource = dto.DataSource,
                URL = dto.URL
            };
        }

        /// <summary>Aplica los cambios del DTO sobre una entidad existente. No toca las colecciones.</summary>
        public static void ApplyUpdate(this Retail entity, UpdateRetailDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Name = dto.Name;
            entity.Zone = dto.Zone;
            entity.DataSource = dto.DataSource;
            entity.URL = dto.URL;
        }

        private static List<ScheduleResponseDto> MapSchedules(ICollection<Schedule>? schedules)
        {
            if (schedules is null)
            {
                return new List<ScheduleResponseDto>();
            }

            return schedules.ToDtoList();
        }
    }
}
