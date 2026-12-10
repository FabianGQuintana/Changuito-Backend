using ChanguitoApp.Application.DTOs.Address;
using ChanguitoApp.Domain.Entities;
using System.Linq.Expressions;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales entre <see cref="Address"/> y sus DTOs.
    /// </summary>
    public static class AddressMapper
    {
        /// <summary>
        /// Proyección usable con <c>.Select(AddressMapper.ToDtoExpression)</c> en listados:
        /// resuelve RetailName sin hacer Include del comercio.
        /// </summary>
        public static readonly Expression<Func<Address, AddressResponseDto>> ToDtoExpression =
            a => new AddressResponseDto
            {
                Id = a.Id,
                Latitude = a.Latitude,
                Longitude = a.Longitude,
                StreetName = a.StreetName,
                RetailNumberStreet = a.RetailNumberStreet,
                RetailId = a.RetailId,
                RetailName = a.Retail == null ? (string?)null : a.Retail.Name,
                CreatedAt = a.CreatedAt,
                LastModifiedAt = a.LastModifiedAt
            };

        /// <summary>Proyecta una entidad a su DTO de respuesta (RetailName solo si la navegación está cargada).</summary>
        public static AddressResponseDto ToDto(this Address entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new AddressResponseDto
            {
                Id = entity.Id,
                Latitude = entity.Latitude,
                Longitude = entity.Longitude,
                StreetName = entity.StreetName,
                RetailNumberStreet = entity.RetailNumberStreet,
                RetailId = entity.RetailId,
                RetailName = entity.Retail?.Name,
                CreatedAt = entity.CreatedAt,
                LastModifiedAt = entity.LastModifiedAt
            };
        }

        /// <summary>Proyecta una colección de entidades a DTOs de respuesta.</summary>
        public static List<AddressResponseDto> ToDtoList(this IEnumerable<Address> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            return entities.Select(ToDto).ToList();
        }

        /// <summary>Crea una nueva entidad a partir del DTO (sin Id ni auditoría: los asigna BaseEntity).</summary>
        public static Address ToEntity(this CreateAddressDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new Address
            {
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                StreetName = dto.StreetName,
                RetailNumberStreet = dto.RetailNumberStreet,
                RetailId = dto.RetailId
            };
        }

        /// <summary>
        /// Aplica los cambios del DTO sobre una entidad existente.
        /// RetailId es inmutable en UpdateAddressDto: no se toca.
        /// </summary>
        public static void ApplyUpdate(this Address entity, UpdateAddressDto dto)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(dto);

            entity.Latitude = dto.Latitude;
            entity.Longitude = dto.Longitude;
            entity.StreetName = dto.StreetName;
            entity.RetailNumberStreet = dto.RetailNumberStreet;
        }
    }
}
