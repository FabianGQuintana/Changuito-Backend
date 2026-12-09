using ChanguitoApp.Application.DTOs.Price;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.UnitTests.Support;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class PriceMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime LastModifiedAt = new(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc);

        private static Price BuildPrice(bool withNavigations = true) => new()
        {
            Id = Guid.NewGuid(),
            Value = 1500.50m,
            Source = "scraping",
            Quantity = "1 litro",
            RetailId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            Retail = withNavigations ? new Retail { Name = "Coto", Zone = "Centro" } : null!,
            Product = withNavigations
                ? new Product
                {
                    Name = "Leche entera",
                    Brand = "Arcor",
                    UnitOfMeasurement = "litro",
                    Image = "https://img/leche.png",
                    CategoryId = Guid.NewGuid()
                }
                : null!,
            CreatedAt = CreatedAt,
            LastModifiedAt = LastModifiedAt
        };

        [Fact]
        public void ToDto_MapsFieldsAndNavigationSummaries()
        {
            var entity = BuildPrice();

            var dto = entity.ToDto();

            Assert.Equal(entity.Id, dto.Id);
            Assert.Equal(1500.50m, dto.Value);
            Assert.Equal("scraping", dto.Source);
            Assert.Equal("1 litro", dto.Quantity);
            Assert.Equal(entity.RetailId, dto.RetailId);
            Assert.Equal("Coto", dto.RetailName);
            Assert.Equal(entity.ProductId, dto.ProductId);
            Assert.Equal("Leche entera", dto.ProductName);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_WithoutNavigations_ReturnsNullSummaries()
        {
            var dto = BuildPrice(withNavigations: false).ToDto();

            Assert.Null(dto.RetailName);
            Assert.Null(dto.ProductName);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Price)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<Price> { BuildPrice(), BuildPrice() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[1].Value, dtos[1].Value);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<Price>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<Price>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsFieldsIncludingForeignKeysAndLeavesAuditToBaseEntity()
        {
            var retailId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var dto = new CreatePriceDto
            {
                Value = 999.99m,
                Source = "manual",
                Quantity = "500 g",
                RetailId = retailId,
                ProductId = productId
            };

            var entity = dto.ToEntity();

            Assert.Equal(999.99m, entity.Value);
            Assert.Equal("manual", entity.Source);
            Assert.Equal("500 g", entity.Quantity);
            Assert.Equal(retailId, entity.RetailId);
            Assert.Equal(productId, entity.ProductId);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreatePriceDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyValueSourceAndQuantityKeepingForeignKeys()
        {
            var entity = BuildPrice();
            var retailId = entity.RetailId;
            var productId = entity.ProductId;
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdatePriceDto
            {
                Value = 1750.75m,
                Source = "flyer",
                Quantity = "1 litro"
            });

            Assert.Equal(1750.75m, entity.Value);
            Assert.Equal("flyer", entity.Source);
            Assert.Equal("1 litro", entity.Quantity);
            Assert.Equal(retailId, entity.RetailId);
            Assert.Equal(productId, entity.ProductId);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Price)null!).ApplyUpdate(new UpdatePriceDto()));
            Assert.Throws<ArgumentNullException>(() => BuildPrice().ApplyUpdate(null!));
        }

        [Fact]
        public void ToDtoExpression_MatchesToDto()
        {
            var withNavigations = BuildPrice();
            DtoAssert.Equal(withNavigations.ToDto(), PriceMapper.ToDtoExpression.Compile()(withNavigations));

            var withoutNavigations = BuildPrice(withNavigations: false);
            DtoAssert.Equal(withoutNavigations.ToDto(), PriceMapper.ToDtoExpression.Compile()(withoutNavigations));
        }
    }
}
