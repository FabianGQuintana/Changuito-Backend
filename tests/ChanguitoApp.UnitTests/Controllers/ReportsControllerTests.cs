using ChanguitoApp.API.Controllers;
using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChanguitoApp.UnitTests.Controllers
{
    public class ReportsControllerTests
    {
        private readonly Mock<IReportService> _service = new();
        private readonly ReportsController _sut;

        public ReportsControllerTests()
        {
            _sut = new ReportsController(_service.Object);
        }

        [Fact]
        public async Task GetPending_Devuelve200ConListaDelServicio()
        {
            var expected = new List<ReportResponseDto> { new() { Id = Guid.NewGuid(), Status = StatusReport.Pending } };
            _service.Setup(s => s.GetPendingAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expected);

            var result = await _sut.GetPending();

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
            Assert.Same(expected, ok.Value);
        }

        [Fact]
        public async Task GetHistory_PasaFiltroDeEstadoYDevuelve200()
        {
            var expected = new List<ReportResponseDto> { new() { Id = Guid.NewGuid(), Status = StatusReport.Aprove } };
            _service.Setup(s => s.GetHistoryAsync(StatusReport.Aprove, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expected);

            var result = await _sut.GetHistory(StatusReport.Aprove);

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
            Assert.Same(expected, ok.Value);
        }

        [Fact]
        public async Task Resolve_DelegadoAlServicioUpdateAsyncYDevuelve200()
        {
            var id = Guid.NewGuid();
            var dto = new UpdateReportDto { Status = StatusReport.Aprove, ResolutionNote = "OK" };
            var expected = new ReportResponseDto { Id = id, Status = StatusReport.Aprove };

            _service.Setup(s => s.UpdateAsync(id, dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expected);

            var result = await _sut.Resolve(id, dto);

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
            Assert.Same(expected, ok.Value);
            _service.Verify(s => s.UpdateAsync(id, dto, It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
