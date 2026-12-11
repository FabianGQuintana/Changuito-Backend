using ChanguitoApp.Application.DTOs.ProductCustomCategory;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.UnitTests.Support;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class ProductCustomCategoryMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime LastModifiedAt = new(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc);

        private static ProductCustomCategory BuildEntity(bool withNavigations = true) => new()
        {
            Id = Guid.NewGuid(),
            CustomCategoryId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            CustomCategory = withNavigations ? new CustomCategory { Name = "Keto" } : null!,
            Product = withNavigations
                ? new Product
                {
                    Name = "Aceite de oliva",
                    Brand = "Cañuelas",
                    UnitOfMeasurement = "litro",
                    Image = "https://img/aceite.png",
                    CategoryId = Guid.NewGuid()
                }
                : null!,
            CreatedAt = CreatedAt,
            LastModifiedAt = LastModifiedAt
        };

        [Fact]
        public void ToDto_MapsFieldsAndNavigationSummaries()
        {
            var entity = BuildEntity();

            var dto = entity.ToDto();

            Assert.Equal(entity.Id, dto.Id);
            Assert.Equal(entity.CustomCategoryId, dto.CustomCategoryId);
            Assert.Equal("Keto", dto.CustomCategoryName);
            Assert.Equal(entity.ProductId, dto.ProductId);
            Assert.Equal("Aceite de oliva", dto.ProductName);
            Assert.Equal("Cañuelas", dto.ProductBrand);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_WithoutNavigations_ReturnsNullSummaries()
        {
            var dto = BuildEntity(withNavigations: false).ToDto();

            Assert.Null(dto.CustomCategoryName);
            Assert.Null(dto.ProductName);
            Assert.Null(dto.ProductBrand);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((ProductCustomCategory)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<ProductCustomCategory> { BuildEntity(), BuildEntity() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[0].CustomCategoryId, dtos[0].CustomCategoryId);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<ProductCustomCategory>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<ProductCustomCategory>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsForeignKeysAndLeavesAuditToBaseEntity()
        {
            var customCategoryId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var entity = new CreateProductCustomCategoryDto
            {
                CustomCategoryId = customCategoryId,
                ProductId = productId
            }.ToEntity();

            Assert.Equal(customCategoryId, entity.CustomCategoryId);
            Assert.Equal(productId, entity.ProductId);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateProductCustomCategoryDto)null!).ToEntity());
        }

        [Fact]
        public void ToDtoExpression_MatchesToDto()
        {
            var withNavigations = BuildEntity();
            DtoAssert.Equal(
                withNavigations.ToDto(),
                ProductCustomCategoryMapper.ToDtoExpression.Compile()(withNavigations));

            var withoutNavigations = BuildEntity(withNavigations: false);
            DtoAssert.Equal(
                withoutNavigations.ToDto(),
                ProductCustomCategoryMapper.ToDtoExpression.Compile()(withoutNavigations));
        }
    }
}
