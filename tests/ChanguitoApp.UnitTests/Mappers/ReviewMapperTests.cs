using ChanguitoApp.Application.DTOs.Review;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.UnitTests.Support;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class ReviewMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static Review BuildReview(bool withNavigations = true) => new()
        {
            Id = Guid.NewGuid(),
            Score = 4,
            Commentary = "Buen precio",
            UserId = Guid.NewGuid(),
            RetailId = Guid.NewGuid(),
            User = withNavigations ? new User
            {
                Name = "Ana",
                LastName = "Pérez",
                Email = "ana@example.com",
                PasswordHash = "hash"
            } : null!,
            Retail = withNavigations ? new Retail { Name = "Coto", Zone = "Centro" } : null!,
            CreatedAt = CreatedAt
        };

        [Fact]
        public void ToDto_MapsFieldsAndNavigationSummaries()
        {
            var entity = BuildReview();

            var dto = entity.ToDto();

            Assert.Equal(entity.Id, dto.Id);
            Assert.Equal(4, dto.Score);
            Assert.Equal("Buen precio", dto.Commentary);
            Assert.Equal(entity.UserId, dto.UserId);
            Assert.Equal("Ana", dto.UserName);
            Assert.Equal(entity.RetailId, dto.RetailId);
            Assert.Equal("Coto", dto.RetailName);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(entity.LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_WithoutNavigations_ReturnsNullSummaries()
        {
            var dto = BuildReview(withNavigations: false).ToDto();

            Assert.Null(dto.UserName);
            Assert.Null(dto.RetailName);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Review)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<Review> { BuildReview(), BuildReview() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[0].Score, dtos[0].Score);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<Review>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<Review>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsFieldsAndLeavesUserIdAndAuditToServiceAndBaseEntity()
        {
            var retailId = Guid.NewGuid();
            var dto = new CreateReviewDto
            {
                RetailId = retailId,
                Score = 5,
                Commentary = "Excelente"
            };

            var entity = dto.ToEntity();

            Assert.Equal(5, entity.Score);
            Assert.Equal("Excelente", entity.Commentary);
            Assert.Equal(retailId, entity.RetailId);
            // UserId lo asigna el servicio: CreateReviewDto no lo trae.
            Assert.Equal(Guid.Empty, entity.UserId);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateReviewDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyEditableFieldsKeepingKeys()
        {
            var entity = BuildReview();
            var userId = entity.UserId;
            var retailId = entity.RetailId;
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateReviewDto { Score = 1, Commentary = "Malo" });

            Assert.Equal(1, entity.Score);
            Assert.Equal("Malo", entity.Commentary);
            Assert.Equal(userId, entity.UserId);
            Assert.Equal(retailId, entity.RetailId);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Review)null!).ApplyUpdate(new UpdateReviewDto()));
            Assert.Throws<ArgumentNullException>(() => BuildReview().ApplyUpdate(null!));
        }

        [Fact]
        public void ToDtoExpression_MatchesToDto()
        {
            var withNavigations = BuildReview();
            DtoAssert.Equal(withNavigations.ToDto(), ReviewMapper.ToDtoExpression.Compile()(withNavigations));

            var withoutNavigations = BuildReview(withNavigations: false);
            DtoAssert.Equal(withoutNavigations.ToDto(), ReviewMapper.ToDtoExpression.Compile()(withoutNavigations));
        }
    }
}
