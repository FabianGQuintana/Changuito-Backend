using ChanguitoApp.Application.DTOs.Schedule;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.UnitTests.Support;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class ScheduleMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static Schedule BuildSchedule(bool withRetail = true) => new()
        {
            Id = Guid.NewGuid(),
            Day = DayOfWeek.Saturday,
            Opening = new TimeOnly(9, 0),
            Closing = new TimeOnly(13, 0),
            RetailId = Guid.NewGuid(),
            Retail = withRetail ? new Retail { Name = "Disco", Zone = "Oeste" } : null!,
            CreatedAt = CreatedAt
        };

        [Fact]
        public void ToDto_MapsFieldsAndRetailName()
        {
            var entity = BuildSchedule();

            var dto = entity.ToDto();

            Assert.Equal(entity.Id, dto.Id);
            Assert.Equal(DayOfWeek.Saturday, dto.Day);
            Assert.Equal(new TimeOnly(9, 0), dto.Opening);
            Assert.Equal(new TimeOnly(13, 0), dto.Closing);
            Assert.Equal(entity.RetailId, dto.RetailId);
            Assert.Equal("Disco", dto.RetailName);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(entity.LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_WithoutRetail_ReturnsNullRetailName()
        {
            var dto = BuildSchedule(withRetail: false).ToDto();

            Assert.Null(dto.RetailName);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Schedule)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<Schedule> { BuildSchedule(), BuildSchedule() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[0].Day, dtos[0].Day);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<Schedule>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<Schedule>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsFieldsIncludingRetailIdAndLeavesAuditToBaseEntity()
        {
            var retailId = Guid.NewGuid();
            var dto = new CreateScheduleDto
            {
                Day = DayOfWeek.Friday,
                Opening = new TimeOnly(10, 0),
                Closing = new TimeOnly(22, 0),
                RetailId = retailId
            };

            var entity = dto.ToEntity();

            Assert.Equal(DayOfWeek.Friday, entity.Day);
            Assert.Equal(new TimeOnly(10, 0), entity.Opening);
            Assert.Equal(new TimeOnly(22, 0), entity.Closing);
            Assert.Equal(retailId, entity.RetailId);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateScheduleDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyEditableFieldsKeepingRetailId()
        {
            var entity = BuildSchedule();
            var retailId = entity.RetailId;
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateScheduleDto
            {
                Day = DayOfWeek.Sunday,
                Opening = new TimeOnly(12, 0),
                Closing = new TimeOnly(20, 0)
            });

            Assert.Equal(DayOfWeek.Sunday, entity.Day);
            Assert.Equal(new TimeOnly(12, 0), entity.Opening);
            Assert.Equal(new TimeOnly(20, 0), entity.Closing);
            Assert.Equal(retailId, entity.RetailId);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Schedule)null!).ApplyUpdate(new UpdateScheduleDto()));
            Assert.Throws<ArgumentNullException>(() => BuildSchedule().ApplyUpdate(null!));
        }

        [Fact]
        public void ToDtoExpression_MatchesToDto()
        {
            var withRetail = BuildSchedule();
            DtoAssert.Equal(withRetail.ToDto(), ScheduleMapper.ToDtoExpression.Compile()(withRetail));

            var withoutRetail = BuildSchedule(withRetail: false);
            DtoAssert.Equal(withoutRetail.ToDto(), ScheduleMapper.ToDtoExpression.Compile()(withoutRetail));
        }
    }
}
