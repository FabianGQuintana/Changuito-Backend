using ChanguitoApp.Application.DTOs.Role;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="Role"/> y sus DTOs.
    /// </summary>
    public static class RoleMapper
    {
        /// <summary>Proyecta una entidad a su DTO de respuesta.</summary>
        public static RoleResponseDto ToDto(this Role entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new RoleResponseDto
            {
                Id = entity.Id,
                NameRol = entity.NameRol,
                Description = entity.Description,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<RoleResponseDto> ToDtoList(this IEnumerable<Role> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).</summary>
        public static Role ToEntity(this CreateRoleDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new Role
            {
                NameRol = dto.NameRol,
                Description = dto.Description
            };
        }

        /// <summary>Aplica los cambios del DTO sobre una entidad existente.</summary>
        public static void ApplyUpdate(this Role entity, UpdateRoleDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.NameRol = dto.NameRol;
            entity.Description = dto.Description;
        }
    }
}
