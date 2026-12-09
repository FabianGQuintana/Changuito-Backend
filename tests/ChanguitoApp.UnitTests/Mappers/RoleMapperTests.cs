using ChanguitoApp.Application.DTOs.Role;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class RoleMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static Role BuildRole() => new()
        {
            Id = Guid.NewGuid(),
            NameRol = UserRole.User,
            Description = "Usuario estándar",
            CreatedAt = CreatedAt
        };

        [Fact]
        public void ToDto_MapsFields()
        {
            var role = BuildRole();

            var dto = role.ToDto();

            Assert.Equal(role.Id, dto.Id);
            Assert.Equal(UserRole.User, dto.NameRol);
            Assert.Equal("Usuario estándar", dto.Description);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(role.LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Role)null!).ToDto());
        }

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<Role> { BuildRole(), BuildRole() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[0].Id, dtos[0].Id);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<Role>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<Role>)null!).ToDtoList());
        }

        [Fact]
        public void ToEntity_MapsFieldsAndLeavesAuditToBaseEntity()
        {
            var dto = new CreateRoleDto
            {
                NameRol = UserRole.Admin,
                Description = "Administrador"
            };

            var entity = dto.ToEntity();

            Assert.Equal(UserRole.Admin, entity.NameRol);
            Assert.Equal("Administrador", entity.Description);
            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        }

        [Fact]
        public void ToEntity_OnNullDto_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateRoleDto)null!).ToEntity());
        }

        [Fact]
        public void ApplyUpdate_UpdatesOnlyEditableFields()
        {
            var entity = BuildRole();
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateRoleDto
            {
                NameRol = UserRole.Admin,
                Description = "Rol actualizado"
            });

            Assert.Equal(UserRole.Admin, entity.NameRol);
            Assert.Equal("Rol actualizado", entity.Description);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((Role)null!).ApplyUpdate(new UpdateRoleDto()));
            Assert.Throws<ArgumentNullException>(() => BuildRole().ApplyUpdate(null!));
        }
    }
}
