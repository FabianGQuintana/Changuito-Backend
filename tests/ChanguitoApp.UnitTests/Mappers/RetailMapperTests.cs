using ChanguitoApp.Application.DTOs.Retail;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class RetailMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static Schedule BuildSchedule() => new()
        {
            Day = DayOfWeek.Monday,
            Opening = new TimeOnly(8, 0),
            Closing = new TimeOnly(18, 0),
            RetailId = Guid.NewGuid()
        };

        private static Retail BuildRetail(params Schedule[] schedules) => new()
        {
            Id = Guid.NewGuid(),
            Name = "Coto",
            Zone = "Norte",
            DataSource = "scraping",
            URL = "https://coto.com",
            Schedules = schedules.ToList(),
            CreatedAt = CreatedAt
        };

        [Fact]
        public void ToDto_MapsFieldsAndSchedules()
        {
            var entity = BuildRetail(BuildSchedule(), BuildSchedule());

            var dto = entity.ToDto();

            Assert.Equal(entity.Id, dto.Id);
            Assert.Equal("Coto", dto.Name);
            Assert.Equal("Norte", dto.Zone);
            Assert.Equal("scraping", dto.DataSource);
            Assert.Equal("https://coto.com", dto.URL);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(entity.LastModifiedAt, dto.LastModifiedAt);
            Assert.NotNull(dto.Schedules);
            Assert.Equal(2, dto.Schedules!.Count);
            Assert.Equal(DayOfWeek.Monday, dto.Schedules[0].Day);
        }

        [Fact]
        public void ToDto_OnNullSchedulesCollection_ReturnsEmptyListNotNull()
        {
            var entity = BuildRetail();
            entity.Schedules = null!;

            var dto = entity.ToDto();

            Assert.NotNull(dto.Schedules);
            Assert.Empty(dto.Schedules!);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Retail)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<Retail> { BuildRetail(), BuildRetail() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[1].Name, dtos[1].Name);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<Retail>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<Retail>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsFieldsAndLeavesAuditToBaseEntity()
        {
            var dto = new CreateRetailDto
            {
                Name = "Carrefour",
                Zone = "Sur",
                DataSource = "manual",
                URL = "https://carrefour.com"
            };

            var entity = dto.ToEntity();

            Assert.Equal("Carrefour", entity.Name);
            Assert.Equal("Sur", entity.Zone);
            Assert.Equal("manual", entity.DataSource);
            Assert.Equal("https://carrefour.com", entity.URL);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateRetailDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyEditableFieldsKeepingCollections()
        {
            var schedule = BuildSchedule();
            var entity = BuildRetail(schedule);
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateRetailDto
            {
                Name = "Jumbo",
                Zone = "Centro",
                DataSource = null,
                URL = null
            });

            Assert.Equal("Jumbo", entity.Name);
            Assert.Equal("Centro", entity.Zone);
            Assert.Null(entity.DataSource);
            Assert.Null(entity.URL);
            Assert.Equal(createdAt, entity.CreatedAt);
            Assert.Single(entity.Schedules);
            Assert.Same(schedule, entity.Schedules.First());
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Retail)null!).ApplyUpdate(new UpdateRetailDto()));
            Assert.Throws<ArgumentNullException>(() => BuildRetail().ApplyUpdate(null!));
        }
    }
}
