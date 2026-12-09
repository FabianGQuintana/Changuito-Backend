using ChanguitoApp.Application.DTOs.User;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using ChanguitoApp.UnitTests.Support;

namespace ChanguitoApp.UnitTests.Mappers
{
    public class UserMapperTests
    {
        private static readonly DateTime CreatedAt = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime LastModifiedAt = new(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc);

        private static User BuildUser(bool withRole = true) => new()
        {
            Id = Guid.NewGuid(),
            Name = "Ana",
            LastName = "Pérez",
            Email = "ana@example.com",
            PasswordHash = "$2a$11$hashsecreto",
            RoleId = Guid.NewGuid(),
            Role = withRole
                ? new Role { NameRol = UserRole.Admin, Description = "Administrador" }
                : null!,
            CreatedAt = CreatedAt,
            LastModifiedAt = LastModifiedAt
        };

        // ---------- ToDto ----------

        [Fact]
        public void ToDto_MapsFieldsAndRoleName()
        {
            var user = BuildUser();

            var dto = user.ToDto();

            Assert.Equal(user.Id, dto.Id);
            Assert.Equal("Ana", dto.Name);
            Assert.Equal("Pérez", dto.LastName);
            Assert.Equal("ana@example.com", dto.Email);
            Assert.Equal(user.RoleId, dto.RoleId);
            Assert.Equal("Admin", dto.RoleName);
            Assert.Equal(CreatedAt, dto.CreatedAt);
            Assert.Equal(LastModifiedAt, dto.LastModifiedAt);
        }

        [Fact]
        public void ToDto_WithoutRole_ReturnsNullRoleName()
        {
            var dto = BuildUser(withRole: false).ToDto();

            Assert.Null(dto.RoleName);
        }

        [Fact]
        public void ToDto_OnNullEntity_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((User)null!).ToDto());
        }

        [Fact]
        public void ResponseDto_DoesNotExposePasswordHash()
        {
            Assert.Null(typeof(UserResponseDto).GetProperty("PasswordHash"));
        }

        // ---------- ToDtoList ----------

        [Fact]
        public void ToDtoList_MapsEveryEntity()
        {
            var entities = new List<User> { BuildUser(), BuildUser() };

            var dtos = entities.ToDtoList();

            Assert.Equal(2, dtos.Count);
            Assert.Equal(entities[0].Id, dtos[0].Id);
            Assert.Equal(entities[1].Email, dtos[1].Email);
        }

        [Fact]
        public void ToDtoList_OnEmptyCollection_ReturnsEmptyListNotNull()
        {
            var dtos = new List<User>().ToDtoList();

            Assert.NotNull(dtos);
            Assert.Empty(dtos);
        }

        [Fact]
        public void ToDtoList_OnNullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<User>)null!).ToDtoList());
        }

        // ---------- ToEntity ----------

        [Fact]
        public void ToEntity_UsesReceivedHashAndIgnoresDtoPassword()
        {
            var dto = new CreateUserDto
            {
                Name = "Luis",
                LastName = "Gómez",
                Email = "luis@example.com",
                Password = "TextoPlanoEnClaro123"
            };

            var entity = dto.ToEntity("$2a$11$hashCalculadoPorElServicio");

            Assert.Equal("Luis", entity.Name);
            Assert.Equal("Gómez", entity.LastName);
            Assert.Equal("luis@example.com", entity.Email);
            Assert.Equal("$2a$11$hashCalculadoPorElServicio", entity.PasswordHash);
            Assert.NotEqual("TextoPlanoEnClaro123", entity.PasswordHash);
        }

        [Fact]
        public void ToEntity_DoesNotAssignIdAuditNorRole()
        {
            var entity = new CreateUserDto { Name = "a", LastName = "b", Email = "c@d.com" }
                .ToEntity("hash");

            Assert.NotEqual(Guid.Empty, entity.Id);
            Assert.True(entity.CreatedAt <= DateTime.UtcNow && entity.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
            Assert.Null(entity.LastModifiedAt);
            Assert.Null(entity.LastModifiedBy);
            Assert.Null(entity.DeletedAt);
            // RoleId lo asigna el servicio: CreateUserDto no lo trae.
            Assert.Equal(Guid.Empty, entity.RoleId);
        }

        [Fact]
        public void ToEntity_OnNullOrHashNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((CreateUserDto)null!).ToEntity("hash"));
            Assert.Throws<ArgumentNullException>(() => new CreateUserDto().ToEntity(null!));
        }

        // ---------- ApplyUpdate ----------

        [Fact]
        public void ApplyUpdate_UpdatesOnlyEditableFields()
        {
            var entity = BuildUser();
            var roleId = entity.RoleId;
            var passwordHash = entity.PasswordHash;
            var createdAt = entity.CreatedAt;

            entity.ApplyUpdate(new UpdateUserDto
            {
                Name = "Nuevo Nombre",
                LastName = "Nuevo Apellido",
                Email = "nuevo@example.com"
            });

            Assert.Equal("Nuevo Nombre", entity.Name);
            Assert.Equal("Nuevo Apellido", entity.LastName);
            Assert.Equal("nuevo@example.com", entity.Email);
            Assert.Equal(roleId, entity.RoleId);
            Assert.Equal(passwordHash, entity.PasswordHash);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void ApplyUpdate_OnNullOrDtoNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ((User)null!).ApplyUpdate(new UpdateUserDto()));
            Assert.Throws<ArgumentNullException>(() => BuildUser().ApplyUpdate(null!));
        }

        // ---------- Paridad con la proyección ----------

        [Fact]
        public void ToDtoExpression_MatchesToDto()
        {
            var withRole = BuildUser();
            DtoAssert.Equal(withRole.ToDto(), UserMapper.ToDtoExpression.Compile()(withRole));

            var withoutRole = BuildUser(withRole: false);
            DtoAssert.Equal(withoutRole.ToDto(), UserMapper.ToDtoExpression.Compile()(withoutRole));
        }
    }
}
