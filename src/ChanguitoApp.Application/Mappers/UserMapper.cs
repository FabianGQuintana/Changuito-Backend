using ChanguitoApp.Application.DTOs.User;
using ChanguitoApp.Domain.Entities;
using System.Linq.Expressions;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="User"/> y sus DTOs.
    /// </summary>
    public static class UserMapper
    {
        /// <summary>
        /// Proyección usable con <c>.Select(UserMapper.ToDtoExpression)</c> en consultas
        /// de listado: evita traer PasswordHash y las colecciones de la entidad.
        /// </summary>
        public static readonly Expression<Func<User, UserResponseDto>> ToDtoExpression =
            u => new UserResponseDto
            {
                Id = u.Id,
                Name = u.Name,
                LastName = u.LastName,
                Email = u.Email,
                RoleId = u.RoleId,
                RoleName = u.Role == null ? (string?)null : u.Role.NameRol.ToString(),
                CreatedAt = u.CreatedAt,
                LastModifiedAt = u.LastModifiedAt
            };

        /// <summary>Proyecta una entidad a su DTO de respuesta. Nunca expone PasswordHash.</summary>
        public static UserResponseDto ToDto(this User entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new UserResponseDto
            {
                Id = entity.Id,
                Name = entity.Name,
                LastName = entity.LastName,
                Email = entity.Email,
                RoleId = entity.RoleId,
                RoleName = entity.Role?.NameRol.ToString(),
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<UserResponseDto> ToDtoList(this IEnumerable<User> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>
        /// Crea una nueva entidad a partir del DTO.
        /// El hash lo calcula el servicio con BCrypt y se recibe por parámetro:
        /// dto.Password jamás se copia a la entidad. RoleId lo asigna el servicio
        /// (CreateUserDto no lo trae). Id y auditoría los asigna BaseEntity.
        /// </summary>
        public static User ToEntity(this CreateUserDto dto, string passwordHash)
        {
            ArgumentNullException.ThrowIfNull(dto);
            ArgumentNullException.ThrowIfNull(passwordHash);

            return new User
            {
                Name = dto.Name,
                LastName = dto.LastName,
                Email = dto.Email,
                PasswordHash = passwordHash
            };
        }

        /// <summary>
        /// Aplica los cambios del DTO sobre una entidad existente.
        /// No toca PasswordHash, RoleId ni los campos de auditoría.
        /// </summary>
        public static void ApplyUpdate(this User entity, UpdateUserDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Name = dto.Name;
            entity.LastName = dto.LastName;
            entity.Email = dto.Email;
        }
    }
}
