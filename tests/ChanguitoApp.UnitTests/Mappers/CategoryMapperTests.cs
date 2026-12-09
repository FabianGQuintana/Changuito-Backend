using ChanguitoApp.Application.DTOs.Category;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class CategoryMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static Category BuildCategory() => new()
        {
            Id = Guid.NewGuid(),
            Name = "Lácteos",
            Description = "Productos lácteos",
            CreatedAt = CreatedAt
        };

        [Fact]
        public void ToDto_MapsFields()
        {
            var category = BuildCategory();

            var dto = category.ToDto();

            Assert.Equal(category.Id, dto.Id);
            Assert.Equal("Lácteos", dto.Name);
            Assert.Equal("Productos lácteos", dto.Description);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(category.LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Category)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<Category> { BuildCategory(), BuildCategory() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[0].Id, dtos[0].Id);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<Category>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<Category>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsFieldsAndLeavesAuditToBaseEntity()
        {
            var dto = new CreateCategoryDto { Name = "Verduras", Description = "Verduras frescas" };

            var entity = dto.ToEntity();

            Assert.Equal("Verduras", entity.Name);
            Assert.Equal("Verduras frescas", entity.Description);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateCategoryDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyEditableFields()
        {
            var entity = BuildCategory();
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateCategoryDto { Name = "Snacks", Description = null });

            Assert.Equal("Snacks", entity.Name);
            Assert.Null(entity.Description);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Category)null!).ApplyUpdate(new UpdateCategoryDto()));
            Assert.Throws<ArgumentNullException>(() => BuildCategory().ApplyUpdate(null!));
        }
    }
}
