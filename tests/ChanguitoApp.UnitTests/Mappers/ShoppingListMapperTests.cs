using ChanguitoApp.Application.DTOs.ShoppingList;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class ShoppingListMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static ShoppingListItem BuildItem() => new()
        {
            Amount = 2,
            ShoppingListId = Guid.NewGuid(),
            ProductId = Guid.NewGuid()
        };

        private static ShoppingList BuildShoppingList(params ShoppingListItem[] items) => new()
        {
            Id = Guid.NewGuid(),
            NameList = "Compras semanales",
            ReferencePrice = 15000m,
            UserId = Guid.NewGuid(),
            Items = items.ToList(),
            CreatedAt = CreatedAt
        };

        [Fact]
        public void ToDto_MapsFieldsAndItems()
        {
            var entity = BuildShoppingList(BuildItem(), BuildItem());

            var dto = entity.ToDto();

            Assert.Equal(entity.Id, dto.Id);
            Assert.Equal("Compras semanales", dto.NameList);
            Assert.Equal(15000m, dto.ReferencePrice);
            Assert.Equal(entity.UserId, dto.UserId);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(entity.LastModifiedAt, dto.LastModifiedAt);
            Assert.NotNull(dto.Items);
            Assert.Equal(2, dto.Items!.Count);
            Assert.Equal(2m, dto.Items[0].Amount);
        }

        [Fact]
        public void ToDto_OnNullItemsCollection_ReturnsEmptyListNotNull()
        {
            var entity = BuildShoppingList();
            entity.Items = null!;

            var dto = entity.ToDto();

            Assert.NotNull(dto.Items);
            Assert.Empty(dto.Items!);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((ShoppingList)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<ShoppingList> { BuildShoppingList(), BuildShoppingList() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[1].NameList, dtos[1].NameList);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<ShoppingList>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<ShoppingList>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsFieldsAndLeavesUserIdAndAuditToServiceAndBaseEntity()
        {
            var dto = new CreateShoppingListDto
            {
                NameList = "Del mes",
                ReferencePrice = 25000m
            };

            var entity = dto.ToEntity();

            Assert.Equal("Del mes", entity.NameList);
            Assert.Equal(25000m, entity.ReferencePrice);
            // UserId lo asigna el servicio: CreateShoppingListDto no lo trae.
            Assert.Equal(Guid.Empty, entity.UserId);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateShoppingListDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyEditableFieldsKeepingUserAndItems()
        {
            var item = BuildItem();
            var entity = BuildShoppingList(item);
            var userId = entity.UserId;
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateShoppingListDto
            {
                NameList = "Actualizada",
                ReferencePrice = 9999m
            });

            Assert.Equal("Actualizada", entity.NameList);
            Assert.Equal(9999m, entity.ReferencePrice);
            Assert.Equal(userId, entity.UserId);
            Assert.Equal(createdAt, entity.CreatedAt);
            Assert.Single(entity.Items);
            Assert.Same(item, entity.Items.First());
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((ShoppingList)null!).ApplyUpdate(new UpdateShoppingListDto()));
            Assert.Throws<ArgumentNullException>(() => BuildShoppingList().ApplyUpdate(null!));
        }
    }
}
