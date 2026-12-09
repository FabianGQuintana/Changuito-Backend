using ChanguitoApp.Application.DTOs.Address;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.UnitTests.Support;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class AddressMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static Address BuildAddress(bool withRetail = true) => new()
        {
            Id = Guid.NewGuid(),
            Latitude = "-34.6037",
            Longitude = "-58.3816",
            StreetName = "Av. Corrientes",
            RetailNumberStreet = 1234,
            RetailId = Guid.NewGuid(),
            Retail = withRetail ? new Retail { Name = "Coto", Zone = "Centro" } : null!,
            CreatedAt = CreatedAt
        };

        [Fact]
        public void ToDto_MapsFieldsAndRetailName()
        {
            var entity = BuildAddress();

            var dto = entity.ToDto();

            Assert.Equal(entity.Id, dto.Id);
            Assert.Equal("-34.6037", dto.Latitude);
            Assert.Equal("-58.3816", dto.Longitude);
            Assert.Equal("Av. Corrientes", dto.StreetName);
            Assert.Equal(1234, dto.RetailNumberStreet);
            Assert.Equal(entity.RetailId, dto.RetailId);
            Assert.Equal("Coto", dto.RetailName);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(entity.LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_WithoutRetail_ReturnsNullRetailName()
        {
            var dto = BuildAddress(withRetail: false).ToDto();

            Assert.Null(dto.RetailName);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Address)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<Address> { BuildAddress(), BuildAddress() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[1].StreetName, dtos[1].StreetName);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<Address>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<Address>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsFieldsIncludingRetailIdAndLeavesAuditToBaseEntity()
        {
            var retailId = Guid.NewGuid();
            var dto = new CreateAddressDto
            {
                Latitude = "-31.4201",
                Longitude = "-64.1888",
                StreetName = "Calle Falsa",
                RetailNumberStreet = 123,
                RetailId = retailId
            };

            var entity = dto.ToEntity();

            Assert.Equal("-31.4201", entity.Latitude);
            Assert.Equal("-64.1888", entity.Longitude);
            Assert.Equal("Calle Falsa", entity.StreetName);
            Assert.Equal(123, entity.RetailNumberStreet);
            Assert.Equal(retailId, entity.RetailId);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateAddressDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyEditableFieldsKeepingRetailId()
        {
            var entity = BuildAddress();
            var retailId = entity.RetailId;
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateAddressDto
            {
                Latitude = "-32.0000",
                Longitude = "-60.0000",
                StreetName = "Otra calle",
                RetailNumberStreet = 999
            });

            Assert.Equal("-32.0000", entity.Latitude);
            Assert.Equal("-60.0000", entity.Longitude);
            Assert.Equal("Otra calle", entity.StreetName);
            Assert.Equal(999, entity.RetailNumberStreet);
            Assert.Equal(retailId, entity.RetailId);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Address)null!).ApplyUpdate(new UpdateAddressDto()));
            Assert.Throws<ArgumentNullException>(() => BuildAddress().ApplyUpdate(null!));
        }

        [Fact]
        public void ToDtoExpression_MatchesToDto()
        {
            var withRetail = BuildAddress();
            DtoAssert.Equal(withRetail.ToDto(), AddressMapper.ToDtoExpression.Compile()(withRetail));

            var withoutRetail = BuildAddress(withRetail: false);
            DtoAssert.Equal(withoutRetail.ToDto(), AddressMapper.ToDtoExpression.Compile()(withoutRetail));
        }
    }
}
