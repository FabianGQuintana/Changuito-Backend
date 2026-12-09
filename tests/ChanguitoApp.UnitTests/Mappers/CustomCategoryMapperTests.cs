using ChanguitoApp.Application.DTOs.CustomCategory;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class CustomCategoryMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static Product BuildProduct(string name = "Leche entera") => new()
        {
            Name = name,
            Brand = "Arcor",
            UnitOfMeasurement = "litro",
            Image = "https://img/leche.png",
            CategoryId = Guid.NewGuid()
        };

        private static ProductCustomCategory BuildJoin(Product? product) => new()
        {
            Id = Guid.NewGuid(),
            CustomCategoryId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            Product = product!
        };

        private static CustomCategory BuildCustomCategory(params ProductCustomCategory[] products)
        {
            var entity = new CustomCategory
            {
                Id = Guid.NewGuid(),
                Name = "Sin gluten",
                UserId = Guid.NewGuid(),
                CreatedAt = CreatedAt
            };

            // Products tiene setter privado: se llena por la colección inicializada.
            foreach (var product in products)
            {
                entity.Products.Add(product);
            }

            return entity;
        }

        [Fact]
        public void ToDto_MapsFieldsAndProductsThroughJoinEntity()
        {
            var entity = BuildCustomCategory(BuildJoin(BuildProduct()), BuildJoin(BuildProduct("Yogur")));

            var dto = entity.ToDto();

            Assert.Equal(entity.Id, dto.Id);
            Assert.Equal("Sin gluten", dto.Name);
            Assert.Equal(entity.UserId, dto.UserId);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(entity.LastModifiedAt, dto.LastModifiedAt);
            Assert.NotNull(dto.Products);
            Assert.Equal(2, dto.Products!.Count);
            Assert.Equal("Leche entera", dto.Products[0].Name);
            Assert.Equal("Yogur", dto.Products[1].Name);
        }

        [Fact]
        public void ToDto_SkipsJoinRowsWithoutProductAndNeverReturnsNullCollection()
        {
            var entity = BuildCustomCategory(BuildJoin(BuildProduct()), BuildJoin(product: null));

            var dto = entity.ToDto();

            Assert.NotNull(dto.Products);
            Assert.Single(dto.Products!);
        }

        [Fact]
        public void ToDto_OnNullProductsCollection_ReturnsEmptyListNotNull()
        {
            var entity = BuildCustomCategory();
            // Setter privado: se fuerza el null para cubrir la rama null-safe del mapper.
            typeof(CustomCategory)
                .GetProperty(nameof(CustomCategory.Products))!
                .SetValue(entity, null);

            var dto = entity.ToDto();

            Assert.NotNull(dto.Products);
            Assert.Empty(dto.Products!);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CustomCategory)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<CustomCategory> { BuildCustomCategory(), BuildCustomCategory() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[1].Name, dtos[1].Name);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<CustomCategory>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<CustomCategory>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsNameAndLeavesUserIdAndAuditToServiceAndBaseEntity()
        {
            var entity = new CreateCustomCategoryDto { Name = "Keto" }.ToEntity();

            Assert.Equal("Keto", entity.Name);
            // UserId lo asigna el servicio: CreateCustomCategoryDto no lo trae.
            Assert.Equal(Guid.Empty, entity.UserId);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateCustomCategoryDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyNameKeepingUserAndAudit()
        {
            var entity = BuildCustomCategory();
            var userId = entity.UserId;
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateCustomCategoryDto { Name = "Vegetariana" });

            Assert.Equal("Vegetariana", entity.Name);
            Assert.Equal(userId, entity.UserId);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CustomCategory)null!).ApplyUpdate(new UpdateCustomCategoryDto()));
            Assert.Throws<ArgumentNullException>(() => BuildCustomCategory().ApplyUpdate(null!));
        }
    }
}
