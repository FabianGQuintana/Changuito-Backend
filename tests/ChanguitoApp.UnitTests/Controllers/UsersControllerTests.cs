using ChanguitoApp.API.Controllers;
using ChanguitoApp.Application.DTOs.User;
using ChanguitoApp.Application.Interfaces.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChanguitoApp.UnitTests.Controllers
{
    public class UsersControllerTests
    {
        private readonly Mock<IUserService> _service = new();
        private readonly UsersController _sut;

        public UsersControllerTests()
        {
            _sut = new UsersController(_service.Object);
        }

        [Fact]
        public async Task GetAll_Devuelve200ConLaLista()
        {
            var users = new List<UserResponseDto> { BuildResponse(Guid.NewGuid()) };
            _service
                .Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(users);

            var result = await _sut.GetAll();

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
            Assert.Same(users, okResult.Value);
        }

        [Fact]
        public async Task GetById_Devuelve200ConElUsuario()
        {
            var user = BuildResponse(Guid.NewGuid());
            _service
                .Setup(s => s.GetByIdAsync(user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            var result = await _sut.GetById(user.Id);

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Same(user, okResult.Value);
        }

        [Fact]
        public async Task Create_Devuelve201ConCreatedAtAction()
        {
            var dto = new CreateUserDto
            {
                Name = "Ana",
                LastName = "Pérez",
                Email = "ana@example.com",
                Password = "Password1"
            };
            var user = BuildResponse(Guid.NewGuid());
            _service
                .Setup(s => s.CreateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            var result = await _sut.Create(dto);

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
            Assert.Equal(nameof(UsersController.GetById), created.ActionName);
            Assert.Equal(user.Id, created.RouteValues!["id"]);
            Assert.Same(user, created.Value);
        }

        [Fact]
        public async Task Update_Devuelve200ConElUsuarioActualizado()
        {
            var id = Guid.NewGuid();
            var dto = new UpdateUserDto
            {
                Name = "Ana",
                LastName = "Pérez",
                Email = "ana@example.com"
            };
            var user = BuildResponse(id);
            _service
                .Setup(s => s.UpdateAsync(id, dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            var result = await _sut.Update(id, dto);

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Same(user, okResult.Value);
        }

        [Fact]
        public async Task Delete_Devuelve204()
        {
            var id = Guid.NewGuid();
            _service
                .Setup(s => s.DeleteAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var result = await _sut.Delete(id);

            Assert.IsType<NoContentResult>(result);
            _service.Verify(s => s.DeleteAsync(id, It.IsAny<CancellationToken>()), Times.Once);
        }

        private static UserResponseDto BuildResponse(Guid id) => new()
        {
            Id = id,
            Name = "Ana",
            LastName = "Pérez",
            Email = "ana@example.com",
            RoleId = Guid.NewGuid(),
            RoleName = "User"
        };
    }
}
