using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Services;
using ChanguitoApp.Application.Validators.Report;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using Moq;
using AppValidationException = ChanguitoApp.Application.Common.Exceptions.ValidationException;

namespace ChanguitoApp.UnitTests.Services
{
    public class ReportServiceTests
    {
        private static readonly DateTimeOffset Now =
            new(2026, 2, 10, 15, 30, 0, TimeSpan.Zero);

        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IReportRepository> _reports = new();
        private readonly Mock<IPriceRepository> _prices = new();
        private readonly Mock<ICurrentUserService> _currentUser = new();
        private readonly ReportService _sut;

        public ReportServiceTests()
        {
            _unitOfWork.SetupGet(u => u.Reports).Returns(_reports.Object);
            _unitOfWork.SetupGet(u => u.Prices).Returns(_prices.Object);

            _prices
                .Setup(p => p.AddAsync(It.IsAny<Price>(), It.IsAny<CancellationToken>()))
                .Returns((Price p, CancellationToken _) => Task.FromResult(p));

            _sut = new ReportService(
                _unitOfWork.Object,
                new CreateReportDtoValidator(),
                new UpdateReportDtoValidator(),
                _currentUser.Object,
                new FixedTimeProvider(Now));
        }

        [Fact]
        public async Task Update_AlAprobarReportePendiente_CreaNuevoPriceYRegistraHistorialEnTransaccion()
        {
            var adminId = SetupAdmin();
            var report = BuildPendingReport();
            var dto = new UpdateReportDto
            {
                Status = StatusReport.Aprove,
                ResolutionNote = "Confirmado en góndola"
            };

            _reports.Setup(r => r.GetByIdWithDetailsAsync(report.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(report);

            var response = await _sut.UpdateAsync(report.Id, dto);

            _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _prices.Verify(p => p.AddAsync(It.Is<Price>(price =>
                price.Value == report.NewValue &&
                price.Source == ReportService.AcceptedSuggestionSource &&
                price.Quantity == report.Price.Quantity &&
                price.RetailId == report.Price.RetailId &&
                price.ProductId == report.Price.ProductId &&
                price.CreatedBy == adminId.ToString()), It.IsAny<CancellationToken>()), Times.Once);
            _reports.Verify(r => r.Update(report), Times.Once);
            _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            Assert.Equal(StatusReport.Aprove, response.Status);
            Assert.Equal(adminId, response.ResolvedByUserId);
            Assert.Equal(Now.UtcDateTime, response.ResolvedAtUtc);
            Assert.Equal("Confirmado en góndola", response.ResolutionNote);
            Assert.NotNull(response.GeneratedPriceId);
            Assert.Equal("Precio viejo en app", response.Description);
        }

        [Fact]
        public async Task Update_AlRechazarReportePendiente_NoCreaPriceYRegistraHistorialEnTransaccion()
        {
            var adminId = SetupAdmin();
            var report = BuildPendingReport();
            var dto = new UpdateReportDto
            {
                Status = StatusReport.Rejected,
                ResolutionNote = "El precio actual es correcto"
            };

            _reports.Setup(r => r.GetByIdWithDetailsAsync(report.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(report);

            var response = await _sut.UpdateAsync(report.Id, dto);

            _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _prices.Verify(p => p.AddAsync(It.IsAny<Price>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);

            Assert.Equal(StatusReport.Rejected, response.Status);
            Assert.Equal(adminId, response.ResolvedByUserId);
            Assert.Equal(Now.UtcDateTime, response.ResolvedAtUtc);
            Assert.Equal("El precio actual es correcto", response.ResolutionNote);
            Assert.Null(response.GeneratedPriceId);
        }

        [Fact]
        public async Task Update_CuandoReporteYaEstaResuelto_LanzaConflictSinAbrirTransaccion()
        {
            SetupAdmin();
            var report = BuildPendingReport();
            report.Status = StatusReport.Aprove;

            _reports.Setup(r => r.GetByIdWithDetailsAsync(report.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(report);

            await Assert.ThrowsAsync<ConflictException>(() => _sut.UpdateAsync(report.Id, new UpdateReportDto
            {
                Status = StatusReport.Rejected,
                ResolutionNote = "Intento duplicado"
            }));

            _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _prices.Verify(p => p.AddAsync(It.IsAny<Price>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Update_SiFallaAlGuardarPrecio_HaceRollbackYRelanzaExcepcion()
        {
            SetupAdmin();
            var report = BuildPendingReport();

            _reports.Setup(r => r.GetByIdWithDetailsAsync(report.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(report);
            _unitOfWork.Setup(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("DB error"));

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.UpdateAsync(report.Id, new UpdateReportDto
            {
                Status = StatusReport.Aprove
            }));

            _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Update_SiNoEsAdmin_LanzaForbiddenException()
        {
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(Guid.NewGuid());
            _currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(false);

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.UpdateAsync(Guid.NewGuid(), new UpdateReportDto
            {
                Status = StatusReport.Aprove
            }));
        }

        [Fact]
        public async Task GetPending_SoloAdmin_DevuelveReportesPendientes()
        {
            SetupAdmin();
            var pending = BuildPendingReport();
            _reports.Setup(r => r.GetByStatusAsync(StatusReport.Pending, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Report> { pending });

            var result = await _sut.GetPendingAsync();

            Assert.Single(result);
            Assert.Equal(pending.Id, result[0].Id);
            Assert.Equal("Leche Entera", result[0].ProductName);
            Assert.Equal("Supermercado Norte", result[0].RetailName);
        }

        [Fact]
        public async Task GetHistory_ConEstadoPending_LanzaValidationException()
        {
            SetupAdmin();

            await Assert.ThrowsAsync<AppValidationException>(
                () => _sut.GetHistoryAsync(StatusReport.Pending));
        }

        [Fact]
        public async Task GetHistory_ConFiltroAprove_DelegadoAlRepositorio()
        {
            SetupAdmin();
            var resolved = BuildPendingReport();
            resolved.Resolve(StatusReport.Aprove, Guid.NewGuid(), Now.UtcDateTime, "OK", Guid.NewGuid());

            _reports.Setup(r => r.GetResolutionHistoryAsync(StatusReport.Aprove, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Report> { resolved });

            var result = await _sut.GetHistoryAsync(StatusReport.Aprove);

            Assert.Single(result);
            Assert.Equal(StatusReport.Aprove, result[0].Status);
            Assert.Equal(resolved.GeneratedPriceId, result[0].GeneratedPriceId);
        }

        [Fact]
        public async Task Create_ConDatosValidos_CreaReportePendiente()
        {
            var userId = Guid.NewGuid();
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(userId);
            _currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(false);

            var price = new Price
            {
                Id = Guid.NewGuid(),
                Value = 1500m,
                Source = "SEPA",
                Quantity = "1 L",
                ProductId = Guid.NewGuid(),
                RetailId = Guid.NewGuid()
            };

            _prices.Setup(p => p.GetByIdAsync(price.Id, It.IsAny<CancellationToken>())).ReturnsAsync(price);
            _reports.Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Report, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            _reports.Setup(r => r.AddAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Report r, CancellationToken _) => r);

            var dto = new CreateReportDto { PriceId = price.Id, NewValue = 1350m, Description = "Precio menor" };
            var result = await _sut.CreateAsync(dto);

            Assert.Equal(StatusReport.Pending, result.Status);
            Assert.Equal(userId, result.UserId);
            Assert.Equal(price.Id, result.PriceId);
            Assert.Equal(1350m, result.NewValue);
            _reports.Verify(r => r.AddAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_CuandoYaExistePendienteParaMismoUsuarioYPrecio_LanzaConflict()
        {
            var userId = Guid.NewGuid();
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(userId);
            _currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(false);

            var price = new Price { Id = Guid.NewGuid(), Value = 1500m, Source = "SEPA", Quantity = "1 L", ProductId = Guid.NewGuid(), RetailId = Guid.NewGuid() };
            _prices.Setup(p => p.GetByIdAsync(price.Id, It.IsAny<CancellationToken>())).ReturnsAsync(price);
            _reports.Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Report, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var dto = new CreateReportDto { PriceId = price.Id, NewValue = 1200m };

            var ex = await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(dto));
            Assert.Contains("Pendiente", ex.Message);
            _reports.Verify(r => r.AddAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Create_OtroUsuarioPuedeReportarMismoPrecio()
        {
            var userId = Guid.NewGuid();
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(userId);
            _currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(false);

            var price = new Price { Id = Guid.NewGuid(), Value = 1500m, Source = "SEPA", Quantity = "1 L", ProductId = Guid.NewGuid(), RetailId = Guid.NewGuid() };
            _prices.Setup(p => p.GetByIdAsync(price.Id, It.IsAny<CancellationToken>())).ReturnsAsync(price);
            // No existe pendiente para ESTE usuario (la consulta ya filtra por userId+priceId+pending)
            _reports.Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Report, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            _reports.Setup(r => r.AddAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Report r, CancellationToken _) => r);

            var dto = new CreateReportDto { PriceId = price.Id, NewValue = 1100m };
            var result = await _sut.CreateAsync(dto);

            Assert.Equal(userId, result.UserId);
            Assert.Equal(price.Id, result.PriceId);
        }

        [Fact]
        public async Task Create_TrasReporteResuelto_UsuarioPuedeReportarDeNuevo()
        {
            var userId = Guid.NewGuid();
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(userId);
            _currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(false);

            var price = new Price { Id = Guid.NewGuid(), Value = 1500m, Source = "SEPA", Quantity = "1 L", ProductId = Guid.NewGuid(), RetailId = Guid.NewGuid() };
            _prices.Setup(p => p.GetByIdAsync(price.Id, It.IsAny<CancellationToken>())).ReturnsAsync(price);
            // El reporte anterior ya fue resuelto, por eso no hay pendiente
            _reports.Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Report, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            _reports.Setup(r => r.AddAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Report r, CancellationToken _) => r);

            var dto = new CreateReportDto { PriceId = price.Id, NewValue = 999m };
            var result = await _sut.CreateAsync(dto);

            Assert.Equal(StatusReport.Pending, result.Status);
            _reports.Verify(r => r.AddAsync(It.IsAny<Report>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetAllAsync_UsuarioNormal_SoloVeLosSuyos()
        {
            var userId = Guid.NewGuid();
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(userId);
            _currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(false);

            var mine = BuildPendingReport();
            mine.UserId = userId;
            _reports.Setup(r => r.GetByUserAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Report> { mine });

            var result = await _sut.GetAllAsync();

            Assert.Single(result);
            Assert.Equal(mine.Id, result[0].Id);
            _reports.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetAllAsync_AdminVeTodosYFiltraPorEstado()
        {
            SetupAdmin();
            var approved = BuildPendingReport();
            approved.Status = StatusReport.Aprove;
            _reports.Setup(r => r.GetByStatusAsync(StatusReport.Aprove, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Report> { approved });

            var result = await _sut.GetAllAsync(status: StatusReport.Aprove);

            Assert.Single(result);
            Assert.Equal(StatusReport.Aprove, result[0].Status);
            _reports.Verify(r => r.GetByStatusAsync(StatusReport.Aprove, It.IsAny<CancellationToken>()), Times.Once);
        }

        private Guid SetupAdmin()
        {
            var adminId = Guid.NewGuid();
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(adminId);
            _currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(true);
            return adminId;
        }

        private static Report BuildPendingReport()
        {
            var productId = Guid.NewGuid();
            var retailId = Guid.NewGuid();
            var priceId = Guid.NewGuid();

            return new Report
            {
                Id = Guid.NewGuid(),
                Status = StatusReport.Pending,
                Description = "Precio viejo en app",
                NewValue = 1350m,
                UserId = Guid.NewGuid(),
                PriceId = priceId,
                User = new User
                {
                    Name = "Juan",
                    LastName = "Gómez",
                    Email = "juan@example.com",
                    PasswordHash = "hash"
                },
                Price = new Price
                {
                    Id = priceId,
                    Value = 1500m,
                    Source = "SEPA",
                    Quantity = "1 L",
                    ProductId = productId,
                    RetailId = retailId,
                    Product = new Product
                    {
                        Id = productId,
                        Name = "Leche Entera",
                        Brand = "La Serenísima",
                        UnitOfMeasurement = "L",
                        Image = "img.png",
                        CategoryId = Guid.NewGuid()
                    },
                    Retail = new Retail
                    {
                        Id = retailId,
                        Name = "Supermercado Norte",
                        Zone = "Centro"
                    }
                }
            };
        }

        private sealed class FixedTimeProvider : TimeProvider
        {
            private readonly DateTimeOffset _now;

            public FixedTimeProvider(DateTimeOffset now) => _now = now;

            public override DateTimeOffset GetUtcNow() => _now;
        }
    }
}
