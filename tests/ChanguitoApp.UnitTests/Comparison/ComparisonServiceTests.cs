using System.Linq.Expressions;
using ChanguitoApp.Application.DTOs.Comparison;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Services;
using ChanguitoApp.Application.Validators.Comparison;
using ChanguitoApp.Domain.Entities;
using Moq;

namespace ChanguitoApp.UnitTests.Comparison
{
    public class ComparisonServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IProductRepository> _products = new();
        private readonly Mock<IPriceRepository> _prices = new();
        private readonly Mock<IRetailProductRepository> _retailProducts = new();
        private readonly Mock<IAddressRepository> _addresses = new();
        private readonly Mock<ICurrentUserService> _currentUser = new();
        private readonly ComparisonService _sut;

        private readonly Product _yerba = NewProduct("Yerba");
        private readonly Product _azucar = NewProduct("Azúcar");
        private readonly Product _leche = NewProduct("Leche");
        private readonly Retail _barato = new() { Name = "Súper Barato", Zone = "Corrientes" };
        private readonly Retail _completo = new() { Name = "Súper Completo", Zone = "Corrientes", Chain = "Carrefour" };

        private readonly Price _baratoYerba;
        private readonly Price _baratoAzucar;
        private readonly Price _completoYerba;
        private readonly Price _completoAzucar;
        private readonly Price _completoLeche;

        private HashSet<(Guid, Guid)> _discontinued = new();

        public ComparisonServiceTests()
        {
            _baratoYerba = NewPrice(_barato, _yerba, 2000m);
            _baratoAzucar = NewPrice(_barato, _azucar, 900m);
            _completoYerba = NewPrice(_completo, _yerba, 2500m);
            _completoAzucar = NewPrice(_completo, _azucar, 1000m);
            _completoLeche = NewPrice(_completo, _leche, 1200m);

            _unitOfWork.SetupGet(u => u.Products).Returns(_products.Object);
            _unitOfWork.SetupGet(u => u.Prices).Returns(_prices.Object);
            _unitOfWork.SetupGet(u => u.RetailProducts).Returns(_retailProducts.Object);
            _unitOfWork.SetupGet(u => u.Addresses).Returns(_addresses.Object);

            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(Guid.NewGuid());

            _products.Setup(p => p.FindAsync(It.IsAny<Expression<Func<Product, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { _yerba, _azucar, _leche });

            _prices.Setup(p => p.GetLatestByProductsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new[]
                {
                    _baratoYerba,
                    _baratoAzucar,
                    _completoYerba,
                    _completoAzucar,
                    _completoLeche,
                });

            _retailProducts.Setup(r => r.GetDiscontinuedPairsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _discontinued);

            _addresses.Setup(a => a.FindAsync(It.IsAny<Expression<Func<Address, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new Address { RetailId = _completo.Id, Latitude = "-27.4692", Longitude = "-58.8306", StreetName = "Av. 3 de Abril", RetailNumberStreet = 1200 }
                });

            _sut = new ComparisonService(_unitOfWork.Object, new CompareListDtoValidator(), _currentUser.Object);
        }

        private CompareListDto List() => new()
        {
            Items =
            {
                new CompareItemDto { ProductId = _yerba.Id, Amount = 1 },
                new CompareItemDto { ProductId = _azucar.Id, Amount = 2 },
                new CompareItemDto { ProductId = _leche.Id, Amount = 1 },
            }
        };

        [Fact]
        public async Task Compare_CalculaTotalCoberturaYFaltantesPorComercio()
        {
            var result = await _sut.CompareAsync(List());

            var completo = result.Retails.Single(r => r.RetailId == _completo.Id);
            Assert.True(completo.IsComplete);
            Assert.Equal(100m, completo.CoveragePercent);
            Assert.Equal(2500m + 2 * 1000m + 1200m, completo.Total);
            Assert.Equal(-27.4692, completo.Latitude);

            var barato = result.Retails.Single(r => r.RetailId == _barato.Id);
            Assert.False(barato.IsComplete);
            Assert.Equal(2, barato.FoundProducts);
            Assert.Equal(66.7m, barato.CoveragePercent);
            Assert.Equal(2000m + 2 * 900m, barato.Total);
            Assert.Equal(_leche.Id, Assert.Single(barato.Missing).ProductId);
        }

        [Fact]
        public async Task Compare_ElMasBaratoIncompleto_AvisaYRecomiendaElCompleto()
        {
            var result = await _sut.CompareAsync(List());

            Assert.Equal(_completo.Id, result.BestCompleteRetailId);
            Assert.Equal(_barato.Id, result.CheapestRetailId);
            Assert.Equal(_completo.Id, result.Retails[0].RetailId); // ordenado por cobertura
            Assert.Contains(result.Warnings, w => w.Contains("Súper Barato") && w.Contains("Leche"));
        }

        [Fact]
        public async Task Compare_ProductoQueElComercioDejoDeInformar_NoCuenta()
        {
            _discontinued = new() { (_completo.Id, _leche.Id) };

            var result = await _sut.CompareAsync(List());

            Assert.Null(result.BestCompleteRetailId);
            Assert.Contains(result.Warnings, w => w.StartsWith("Ningún comercio tiene toda tu lista"));
            Assert.Equal(_leche.Id, Assert.Single(result.MissingEverywhere).ProductId);
        }

        [Fact]
        public async Task Compare_ListaVacia_LanzaValidationException()
            => await Assert.ThrowsAsync<ChanguitoApp.Application.Common.Exceptions.ValidationException>(
                () => _sut.CompareAsync(new CompareListDto()));

        [Fact]
        public async Task Compare_SinSesion_FuncionaIgual()
        {
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(false);
            _currentUser.SetupGet(c => c.UserId).Returns((Guid?)null);

            var result = await _sut.CompareAsync(List());

            Assert.Equal(2, result.Retails.Count);
        }

        [Fact]
        public async Task Compare_Precios_IncluyenPriceId()
        {
            var result = await _sut.CompareAsync(List());

            var completo = result.Retails.Single(r => r.RetailId == _completo.Id);
            var yerbaItem = completo.Items.Single(i => i.ProductId == _yerba.Id);
            Assert.Equal(_completoYerba.Id, yerbaItem.PriceId);

            var azucarItem = completo.Items.Single(i => i.ProductId == _azucar.Id);
            Assert.Equal(_completoAzucar.Id, azucarItem.PriceId);

            var barato = result.Retails.Single(r => r.RetailId == _barato.Id);
            var baratoYerba = barato.Items.Single(i => i.ProductId == _yerba.Id);
            Assert.Equal(_baratoYerba.Id, baratoYerba.PriceId);
        }

        [Fact]
        public async Task CompareShoppingList_SinSesion_LanzaUnauthorized()
        {
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(false);
            _currentUser.SetupGet(c => c.UserId).Returns((Guid?)null);

            await Assert.ThrowsAsync<ChanguitoApp.Application.Common.Exceptions.UnauthorizedException>(
                () => _sut.CompareShoppingListAsync(Guid.NewGuid()));
        }

        private static Product NewProduct(string name) => new()
        {
            Name = name, Brand = "Marca", Image = "", UnitOfMeasurement = "unidad"
        };

        private static Price NewPrice(Retail retail, Product product, decimal value) => new()
        {
            RetailId = retail.Id, Retail = retail, ProductId = product.Id, Product = product,
            Value = value, Quantity = "1", Source = "SEPA"
        };
    }
}
