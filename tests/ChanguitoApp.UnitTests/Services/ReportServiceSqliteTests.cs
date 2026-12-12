using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Services;
using ChanguitoApp.Application.Validators.Report;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using ChanguitoApp.Infrastructure.Persistence;
using ChanguitoApp.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace ChanguitoApp.UnitTests.Services
{
    /// <summary>
    /// Prueba de integración liviana con SQLite para detectar errores de traducción LINQ->SQL
    /// que los mocks no detectan (ej. usar propiedades calculadas en expresiones EF).
    /// </summary>
    public class ReportServiceSqliteTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<ChanguitoDbContext> _options;

        public ReportServiceSqliteTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            _options = new DbContextOptionsBuilder<ChanguitoDbContext>()
                .UseSqlite(_connection)
                .Options;

            using var context = new ChanguitoDbContext(_options);
            context.Database.EnsureCreated();
        }

        [Fact]
        public async Task CreateAsync_DuplicadoPendiente_SeTraduceASqlYDevuelveConflict()
        {
            var (user, otherUser, price) = await SeedAsync();

            var currentUser = new Mock<ICurrentUserService>();
            currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            currentUser.SetupGet(c => c.UserId).Returns(user.Id);
            currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(false);

            // Primer reporte: OK
            await using (var context = new ChanguitoDbContext(_options))
            {
                var sut = BuildService(context, currentUser.Object);
                var result = await sut.CreateAsync(new CreateReportDto { PriceId = price.Id, NewValue = 999m, Description = "bajo" });

                Assert.Equal(StatusReport.Pending, result.Status);
                Assert.Equal(user.Id, result.UserId);
            }

            // Mismo usuario + mismo precio: 409 (y la consulta debe traducirse a SQL)
            await using (var context = new ChanguitoDbContext(_options))
            {
                var sut = BuildService(context, currentUser.Object);
                var ex = await Assert.ThrowsAsync<ConflictException>(() =>
                    sut.CreateAsync(new CreateReportDto { PriceId = price.Id, NewValue = 888m }));
                Assert.Contains("Pendiente", ex.Message);
            }

            // Otro usuario puede reportar el mismo precio
            var otherCurrentUser = new Mock<ICurrentUserService>();
            otherCurrentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            otherCurrentUser.SetupGet(c => c.UserId).Returns(otherUser.Id);
            otherCurrentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(false);

            await using (var context = new ChanguitoDbContext(_options))
            {
                var sut = BuildService(context, otherCurrentUser.Object);
                var result = await sut.CreateAsync(new CreateReportDto { PriceId = price.Id, NewValue = 777m });
                Assert.Equal(otherUser.Id, result.UserId);
                Assert.Equal(StatusReport.Pending, result.Status);
            }
        }

        private static ReportService BuildService(ChanguitoDbContext context, ICurrentUserService currentUser)
        {
            var uow = new UnitOfWork(context);
            return new ReportService(
                uow,
                new CreateReportDtoValidator(),
                new UpdateReportDtoValidator(),
                currentUser,
                TimeProvider.System);
        }

        private async Task<(User user, User otherUser, Price price)> SeedAsync()
        {
            await using var context = new ChanguitoDbContext(_options);

            var role = await context.Set<Role>().FirstAsync(r => r.NameRol == UserRole.User);

            var user = new User { Name = "Ana", LastName = "Perez", Email = "ana@test.com", PasswordHash = "h", RoleId = role.Id };
            var otherUser = new User { Name = "Beto", LastName = "Perez", Email = "beto@test.com", PasswordHash = "h", RoleId = role.Id };
            context.Set<User>().AddRange(user, otherUser);

            var category = new Category { Name = "Lacteos", Description = "d" };
            context.Set<Category>().Add(category);

            var product = new Product { Name = "Leche", Brand = "X", Image = "img", UnitOfMeasurement = "l", Category = category };
            context.Set<Product>().Add(product);

            var retail = new Retail { Name = "Super", Zone = "Ctes" };
            context.Set<Retail>().Add(retail);

            var price = new Price { Value = 1000m, Source = "SEPA", Quantity = "1", Retail = retail, Product = product };
            context.Set<Price>().Add(price);

            await context.SaveChangesAsync();
            return (user, otherUser, price);
        }

        public void Dispose()
        {
            _connection.Dispose();
        }
    }
}
