using ChanguitoApp.API.Controllers;
using ChanguitoApp.Application.DTOs.Auth;
using ChanguitoApp.Application.DTOs.User;
using ChanguitoApp.Application.Interfaces.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChanguitoApp.UnitTests.Controllers
{
    public class AuthControllerTests
    {
        private readonly Mock<IAuthService> _authService = new();
        private readonly AuthController _sut;

        public AuthControllerTests()
        {
            _sut = new AuthController(_authService.Object);
        }

        [Fact]
        public async Task Register_Devuelve201ConLaRespuestaDelServicio()
        {
            var dto = new RegisterDto
            {
                Name = "Ana",
                LastName = "Pérez",
                Email = "ana@example.com",
                Password = "Password1"
            };
            var response = BuildResponse();

            _authService
                .Setup(s => s.RegisterAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            var result = await _sut.Register(dto);

            var objectResult = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status201Created, objectResult.StatusCode);
            Assert.Same(response, objectResult.Value);
            _authService.Verify(s => s.RegisterAsync(dto, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Login_Devuelve200ConLaRespuestaDelServicio()
        {
            var dto = new LoginDto { Email = "ana@example.com", Password = "Password1" };
            var response = BuildResponse();

            _authService
                .Setup(s => s.LoginAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            var result = await _sut.Login(dto);

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
            Assert.Same(response, okResult.Value);
            _authService.Verify(s => s.LoginAsync(dto, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Refresh_Devuelve200ConLosNuevosTokens()
        {
            var dto = new RefreshTokenRequestDto { RefreshToken = "raw-refresh" };
            var response = BuildResponse();

            _authService
                .Setup(s => s.RefreshAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            var result = await _sut.Refresh(dto);

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
            Assert.Same(response, okResult.Value);
            _authService.Verify(s => s.RefreshAsync(dto, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Revoke_Devuelve204NoContent()
        {
            var dto = new RevokeTokenRequestDto { RefreshToken = "raw-refresh" };

            var result = await _sut.Revoke(dto);

            Assert.IsType<NoContentResult>(result);
            _authService.Verify(s => s.RevokeAsync(dto, It.IsAny<CancellationToken>()), Times.Once);
        }

        private static AuthResponseDto BuildResponse() => new()
        {
            AccessToken = "token-jwt",
            TokenType = "Bearer",
            ExpiresAt = new DateTime(2026, 1, 1, 12, 30, 0, DateTimeKind.Utc),
            RefreshToken = "refresh-token",
            RefreshTokenExpiresAt = new DateTime(2026, 1, 8, 12, 0, 0, DateTimeKind.Utc),
            User = new UserResponseDto
            {
                Id = Guid.NewGuid(),
                Name = "Ana",
                LastName = "Pérez",
                Email = "ana@example.com"
            }
        };
    }
}
