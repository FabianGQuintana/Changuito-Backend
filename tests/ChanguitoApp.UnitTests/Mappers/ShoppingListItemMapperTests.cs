using ChanguitoApp.Application.DTOs.ShoppingListItem;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.UnitTests.Support;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class ShoppingListItemMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static ShoppingListItem BuildItem(bool withProduct = true) => new()
        {
            Id = Guid.NewGuid(),
            Amount = 3,
            ShoppingListId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            Product = withProduct
                ? new Product
                {
                    Name = "Arroz",
                    Brand = "Gallo",
                    UnitOfMeasurement = "kg",
                    Image = "https://img/arroz.png",
                    CategoryId = Guid.NewGuid()
                }
                : null!,
            CreatedAt = CreatedAt
        };

        [Fact]
        public void ToDto_MapsFieldsAndProductData()
        {
            var entity = BuildItem();

            var dto = entity.ToDto();

            Assert.Equal(entity.Id, dto.Id);
            Assert.Equal(entity.ShoppingListId, dto.ShoppingListId);
            Assert.Equal(entity.ProductId, dto.ProductId);
            Assert.Equal("Arroz", dto.ProductName);
            Assert.Equal("Gallo", dto.ProductBrand);
            Assert.Equal("kg", dto.UnitOfMeasurement);
            Assert.Equal(3m, dto.Amount);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(entity.LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_WithoutProduct_ReturnsNullProductData()
        {
            var dto = BuildItem(withProduct: false).ToDto();

            Assert.Null(dto.ProductName);
            Assert.Null(dto.ProductBrand);
            Assert.Null(dto.UnitOfMeasurement);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((ShoppingListItem)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<ShoppingListItem> { BuildItem(), BuildItem() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[1].Amount, dtos[1].Amount);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<ShoppingListItem>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<ShoppingListItem>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsFieldsIncludingForeignKeysAndLeavesAuditToBaseEntity()
        {
            var shoppingListId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var dto = new CreateShoppingListItemDto
            {
                ShoppingListId = shoppingListId,
                ProductId = productId,
                Amount = 1.5m
            };

            var entity = dto.ToEntity();

            Assert.Equal(shoppingListId, entity.ShoppingListId);
            Assert.Equal(productId, entity.ProductId);
            Assert.Equal(1.5m, entity.Amount);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateShoppingListItemDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyAmountKeepingKeys()
        {
            var entity = BuildItem();
            var shoppingListId = entity.ShoppingListId;
            var productId = entity.ProductId;
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateShoppingListItemDto { Amount = 7 });

            Assert.Equal(7m, entity.Amount);
            Assert.Equal(shoppingListId, entity.ShoppingListId);
            Assert.Equal(productId, entity.ProductId);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((ShoppingListItem)null!).ApplyUpdate(new UpdateShoppingListItemDto()));
            Assert.Throws<ArgumentNullException>(() => BuildItem().ApplyUpdate(null!));
        }

        [Fact]
        public void ToDtoExpression_MatchesToDto()
        {
            var withProduct = BuildItem();
            DtoAssert.Equal(withProduct.ToDto(), ShoppingListItemMapper.ToDtoExpression.Compile()(withProduct));

            var withoutProduct = BuildItem(withProduct: false);
            DtoAssert.Equal(withoutProduct.ToDto(), ShoppingListItemMapper.ToDtoExpression.Compile()(withoutProduct));
        }
    }
}
