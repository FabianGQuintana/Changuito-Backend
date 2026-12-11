using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using ChanguitoApp.UnitTests.Support;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class ReportMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static Report BuildReport(bool withNavigations = true) => new()
        {
            Id = Guid.NewGuid(),
            Status = StatusReport.Pending,
            Description = "Precio desactualizado",
            NewValue = 1200m,
            UserId = Guid.NewGuid(),
            PriceId = Guid.NewGuid(),
            User = withNavigations ? new User
            {
                Name = "Ana",
                LastName = "Pérez",
                Email = "ana@example.com",
                PasswordHash = "hash"
            } : null!,
            Price = withNavigations ? new Price
            {
                Value = 1500m,
                Source = "scraping",
                Quantity = "1 litro",
                RetailId = Guid.NewGuid(),
                ProductId = Guid.NewGuid()
            } : null!,
            CreatedAt = CreatedAt
        };

        [Fact]
        public void ToDto_MapsFieldsAndNavigationSummaries()
        {
            var entity = BuildReport();

            var dto = entity.ToDto();

            Assert.Equal(entity.Id, dto.Id);
            Assert.Equal(StatusReport.Pending, dto.Status);
            Assert.Equal("Precio desactualizado", dto.Description);
            Assert.Equal(1200m, dto.NewValue);
            Assert.Equal(entity.UserId, dto.UserId);
            Assert.Equal("Ana", dto.UserName);
            Assert.Equal(entity.PriceId, dto.PriceId);
            Assert.Equal(1500m, dto.CurrentPriceValue);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(entity.LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_WithoutNavigations_ReturnsNullSummaries()
        {
            var dto = BuildReport(withNavigations: false).ToDto();

            Assert.Null(dto.UserName);
            Assert.Null(dto.CurrentPriceValue);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Report)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<Report> { BuildReport(), BuildReport() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[1].NewValue, dtos[1].NewValue);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<Report>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<Report>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_DefaultsStatusToPendingAndLeavesUserIdAndAuditToServiceAndBaseEntity()
        {
            var priceId = Guid.NewGuid();
            var dto = new CreateReportDto
            {
                PriceId = priceId,
                NewValue = 900m,
                Description = "Oportunidad"
            };

            var entity = dto.ToEntity();

            // CreateReportDto no trae Status: se crea como Pending (decisión de negocio confirmada).
            Assert.Equal(StatusReport.Pending, entity.Status);
            Assert.Equal(900m, entity.NewValue);
            Assert.Equal("Oportunidad", entity.Description);
            Assert.Equal(priceId, entity.PriceId);
            // UserId lo asigna el servicio: CreateReportDto no lo trae.
            Assert.Equal(Guid.Empty, entity.UserId);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateReportDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyStatusAndDescriptionKeepingNewValueAndKeys()
        {
            var entity = BuildReport();
            var userId = entity.UserId;
            var priceId = entity.PriceId;
            var newValue = entity.NewValue;
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateReportDto
            {
                Status = StatusReport.Aprove,
                Description = "Revisado"
            });

            Assert.Equal(StatusReport.Aprove, entity.Status);
            Assert.Equal("Revisado", entity.Description);
            // NewValue no es editable en UpdateReportDto.
            Assert.Equal(newValue, entity.NewValue);
            Assert.Equal(userId, entity.UserId);
            Assert.Equal(priceId, entity.PriceId);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Report)null!).ApplyUpdate(new UpdateReportDto()));
            Assert.Throws<ArgumentNullException>(() => BuildReport().ApplyUpdate(null!));
        }

        [Fact]
        public void ToDtoExpression_MatchesToDto()
        {
            var withNavigations = BuildReport();
            DtoAssert.Equal(withNavigations.ToDto(), ReportMapper.ToDtoExpression.Compile()(withNavigations));

            var withoutNavigations = BuildReport(withNavigations: false);
            DtoAssert.Equal(withoutNavigations.ToDto(), ReportMapper.ToDtoExpression.Compile()(withoutNavigations));
        }
    }
}
