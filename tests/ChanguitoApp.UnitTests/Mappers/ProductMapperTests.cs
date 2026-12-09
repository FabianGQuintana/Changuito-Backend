using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.UnitTests.Support;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class ProductMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static Product BuildProduct(bool withCategory = true) => new()
        {
            Id = Guid.NewGuid(),
            Name = "Leche entera",
            Brand = "Arcor",
            UnitOfMeasurement = "litro",
            Image = "https://img/leche.png",
            Description = "Leche entera 1L",
            CategoryId = Guid.NewGuid(),
            Category = withCategory
                ? new Category { Name = "Lácteos" }
                : null!,
            CreatedAt = CreatedAt
        };

        [Fact]
        public void ToDto_MapsFieldsAndCategoryName()
        {
            var product = BuildProduct();

            var dto = product.ToDto();

            Assert.Equal(product.Id, dto.Id);
            Assert.Equal("Leche entera", dto.Name);
            Assert.Equal("Arcor", dto.Brand);
            Assert.Equal("litro", dto.UnitOfMeasurement);
            Assert.Equal("https://img/leche.png", dto.Image);
            Assert.Equal("Leche entera 1L", dto.Description);
            Assert.Equal(product.CategoryId, dto.CategoryId);
            Assert.Equal("Lácteos", dto.CategoryName);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(product.LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_WithoutCategory_ReturnsNullCategoryName()
        {
            var dto = BuildProduct(withCategory: false).ToDto();

            Assert.Null(dto.CategoryName);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Product)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<Product> { BuildProduct(), BuildProduct() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[1].Name, dtos[1].Name);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<Product>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<Product>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsFieldsAndLeavesAuditToBaseEntity()
        {
            var categoryId = Guid.NewGuid();
            var dto = new CreateProductDto
            {
                Name = "Yogur",
                Brand = "Ilolay",
                UnitOfMeasurement = "unidad",
                Image = "https://img/yogur.png",
                Description = "Yogur bebible",
                CategoryId = categoryId
            };

            var entity = dto.ToEntity();

            Assert.Equal("Yogur", entity.Name);
            Assert.Equal("Ilolay", entity.Brand);
            Assert.Equal("unidad", entity.UnitOfMeasurement);
            Assert.Equal("https://img/yogur.png", entity.Image);
            Assert.Equal("Yogur bebible", entity.Description);
            Assert.Equal(categoryId, entity.CategoryId);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateProductDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyEditableFields()
        {
            var entity = BuildProduct();
            var createdAt = entity.CreatedAt;
            var newCategoryId = Guid.NewGuid();

            entity.ApplyUpdate(new UpdateProductDto
            {
                Name = "Queso cremoso",
                Brand = "La Serenísima",
                UnitOfMeasurement = "kg",
                Image = "https://img/queso.png",
                Description = null,
                CategoryId = newCategoryId
            });

            Assert.Equal("Queso cremoso", entity.Name);
            Assert.Equal("La Serenísima", entity.Brand);
            Assert.Equal("kg", entity.UnitOfMeasurement);
            Assert.Equal("https://img/queso.png", entity.Image);
            Assert.Null(entity.Description);
            Assert.Equal(newCategoryId, entity.CategoryId);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Product)null!).ApplyUpdate(new UpdateProductDto()));
            Assert.Throws<ArgumentNullException>(() => BuildProduct().ApplyUpdate(null!));
        }

        [Fact]
        public void ToDtoExpression_MatchesToDto()
        {
            var withCategory = BuildProduct();
            DtoAssert.Equal(withCategory.ToDto(), ProductMapper.ToDtoExpression.Compile()(withCategory));

            var withoutCategory = BuildProduct(withCategory: false);
            DtoAssert.Equal(withoutCategory.ToDto(), ProductMapper.ToDtoExpression.Compile()(withoutCategory));
        }
    }
}
