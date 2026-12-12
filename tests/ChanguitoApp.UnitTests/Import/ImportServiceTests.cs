using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Application.Interfaces.Services;
using System.Runtime.CompilerServices;
using ChanguitoApp.Application.DTOs.Import;
using ChanguitoApp.Application.Import;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Import;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Services;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace ChanguitoApp.UnitTests.Import
{
    public class ImportServiceTests
    {
        private const string KnownEan = "7791234000012";
        private const string NewEan = "7791234000029";

        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IRetailRepository> _retails = new();
        private readonly Mock<IAddressRepository> _addresses = new();
        private readonly Mock<IScheduleRepository> _schedules = new();
        private readonly Mock<IProductRepository> _products = new();
        private readonly Mock<IPriceRepository> _prices = new();
        private readonly Mock<ICategoryRepository> _categories = new();
        private readonly Mock<IRetailProductRepository> _retailProducts = new();
        private readonly Mock<IImportRunRepository> _runs = new();

        private readonly Retail _retail = new() { Name = "Carrefour Centro", Zone = "Corrientes", ExternalId = "SEPA:10-1-561" };
        private readonly Guid _knownProductId = Guid.NewGuid();
        private readonly List<Price> _addedPrices = new();
        private readonly List<Product> _addedProducts = new();
        private readonly List<RetailProduct> _addedRetailProducts = new();
        private ImportRun? _run;
        private ImportOptions _options = new();
        private readonly Mock<IProductAutoCategorizer> _autoCategorizer = new();

        public ImportServiceTests()
        {
            _unitOfWork.SetupGet(u => u.Retails).Returns(_retails.Object);
            _unitOfWork.SetupGet(u => u.Addresses).Returns(_addresses.Object);
            _unitOfWork.SetupGet(u => u.Schedules).Returns(_schedules.Object);
            _unitOfWork.SetupGet(u => u.Products).Returns(_products.Object);
            _unitOfWork.SetupGet(u => u.Prices).Returns(_prices.Object);
            _unitOfWork.SetupGet(u => u.Categories).Returns(_categories.Object);
            _unitOfWork.SetupGet(u => u.RetailProducts).Returns(_retailProducts.Object);
            _unitOfWork.SetupGet(u => u.ImportRuns).Returns(_runs.Object);

            _categories.Setup(c => c.GetByNameAsync("Sin categorizar", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Category { Name = "Sin categorizar" });

            _retails.Setup(r => r.GetByExternalIdAsync(_retail.ExternalId!, It.IsAny<CancellationToken>()))
                .ReturnsAsync(_retail);

            _products.Setup(p => p.GetEanIndexAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, Guid> { [KnownEan] = _knownProductId });
            _products.Setup(p => p.GetBrandCategoryCountsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<BrandCategoryCount>());
            _products.Setup(p => p.GetCandidatesWithoutEanAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<ProductMatchCandidate>());
            _products.Setup(p => p.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
                .Callback<Product, CancellationToken>((p, _) => _addedProducts.Add(p))
                .ReturnsAsync((Product p, CancellationToken _) => p);

            _retailProducts.Setup(r => r.GetByRetailAsync(_retail.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<RetailProduct>());
            _retailProducts.Setup(r => r.AddAsync(It.IsAny<RetailProduct>(), It.IsAny<CancellationToken>()))
                .Callback<RetailProduct, CancellationToken>((rp, _) => _addedRetailProducts.Add(rp))
                .ReturnsAsync((RetailProduct rp, CancellationToken _) => rp);

            _prices.Setup(p => p.AddAsync(It.IsAny<Price>(), It.IsAny<CancellationToken>()))
                .Callback<Price, CancellationToken>((p, _) => _addedPrices.Add(p))
                .ReturnsAsync((Price p, CancellationToken _) => p);

            _runs.Setup(r => r.AddAsync(It.IsAny<ImportRun>(), It.IsAny<CancellationToken>()))
                .Callback<ImportRun, CancellationToken>((r, _) => _run = r)
                .ReturnsAsync((ImportRun r, CancellationToken _) => r);
            _runs.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _run);
        }

        private FakeSource? _source;

        private ImportService CreateSut(params SourceRowDto[] rows) => CreateSutWithVersion(null, rows);

        private ImportService CreateSutWithVersion(string? version, params SourceRowDto[] rows)
        {
            var branch = new SourceBranchDto(
                new SourceRetailDto(_retail.ExternalId!, "Carrefour", "Centro", null, "Av. 3 de Abril", "1200",
                    -27.46, -58.83, "Corrientes", "AR-W", new Dictionary<DayOfWeek, string>()),
                rows, 0);

            return new ImportService(
                _unitOfWork.Object,
                new IPriceSource[] { _source = new FakeSource(branch, version) },
                new ImportQueue(),
                Mock.Of<ICurrentUserService>(),
                Options.Create(_options),
                _autoCategorizer.Object,
                NullLogger<ImportService>.Instance);
        }

        private void LatestPriceIs(decimal value, string quantity)
            => _prices.Setup(p => p.GetLatestByRetailAsync(_retail.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new Price { ProductId = _knownProductId, RetailId = _retail.Id, Value = value, Quantity = quantity, Source = "SEPA" } });

        private static SourceRowDto Yerba(decimal price)
            => new(KnownEan, KnownEan, "YERBA PLAYADITO 500 GR", "PLAYADITO", 500, "gr", price);

        [Fact]
        public async Task Run_PrecioIgualAlUltimo_NoCreaPrecio()
        {
            LatestPriceIs(2150.50m, "0.5");

            var result = await CreateSut(Yerba(2150.50m)).RunAsync("SEPA");

            Assert.Empty(_addedPrices);
            Assert.Equal(1, result.PricesUnchanged);
            Assert.Equal(nameof(ImportRunStatus.Succeeded), result.RunStatus);
        }

        [Fact]
        public async Task Run_PrecioDistinto_AgregaPrecioNuevoAlHistorial()
        {
            LatestPriceIs(2000m, "0.5");

            var result = await CreateSut(Yerba(2150.50m)).RunAsync("SEPA");

            var price = Assert.Single(_addedPrices);
            Assert.Equal(_knownProductId, price.ProductId);
            Assert.Equal(2150.50m, price.Value);
            Assert.Equal("0.5", price.Quantity);
            Assert.Equal("SEPA", price.Source);
            Assert.Equal(1, result.PricesCreated);
        }

        [Fact]
        public async Task Run_EanDesconocido_CreaProductoYPrecio()
        {
            LatestPriceIs(1m, "1");

            var result = await CreateSut(new SourceRowDto(NewEan, NewEan, "FIDEOS TALLARIN 500 GR", "MAROLIO", 500, "gr", 900m))
                .RunAsync("SEPA");

            var product = Assert.Single(_addedProducts);
            Assert.Equal(NewEan, product.Ean);
            Assert.Equal("Fideos Tallarin 500 Gr", product.Name);
            Assert.Equal("Marolio", product.Brand);
            Assert.Equal("kg", product.UnitOfMeasurement);
            Assert.Equal(product.Id, Assert.Single(_addedPrices).ProductId);
            Assert.Equal(1, result.ProductsCreated);
        }

        [Fact]
        public async Task Run_EanDesconocidoConReglaQueCoincide_UsaLaCategoriaExistente()
        {
            LatestPriceIs(1m, "1");
            var pantry = new Category { Name = "Almacén" };
            _categories.Setup(c => c.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new Category { Name = "Sin categorizar" }, pantry });
            _options = new ImportOptions
            {
                CategoryRules = { new CategoryRuleOption { CategoryName = "Almacen", Keywords = { "fideo*" } } }
            };

            await CreateSut(new SourceRowDto(NewEan, NewEan, "FIDEOS TALLARIN 500 GR", "MAROLIO", 500, "gr", 900m))
                .RunAsync("SEPA");

            Assert.Equal(pantry.Id, Assert.Single(_addedProducts).CategoryId);
            _categories.Verify(c => c.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Run_EanDesconocidoConReglaDeCategoriaInexistente_LaCreaUnaSolaVez()
        {
            LatestPriceIs(1m, "1");
            var added = new List<Category>();
            _categories.Setup(c => c.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
                .Callback<Category, CancellationToken>((c, _) => added.Add(c))
                .ReturnsAsync((Category c, CancellationToken _) => c);
            _options = new ImportOptions
            {
                CategoryRules = { new CategoryRuleOption { CategoryName = "Almacén", Keywords = { "fideo*" } } }
            };

            await CreateSut(
                    new SourceRowDto(NewEan, NewEan, "FIDEOS TALLARIN 500 GR", "MAROLIO", 500, "gr", 900m),
                    new SourceRowDto("7791234000036", "7791234000036", "FIDEOS MOSTACHOL 500 GR", "MAROLIO", 500, "gr", 900m))
                .RunAsync("SEPA");

            var category = Assert.Single(added, c => c.Name == "Almacén");
            Assert.All(_addedProducts, p => Assert.Equal(category.Id, p.CategoryId));
        }

        [Fact]
        public async Task Run_EanDesconocidoSinReglaQueCoincida_UsaLaCategoriaDominanteDeLaMarca()
        {
            LatestPriceIs(1m, "1");
            var pantry = new Category { Name = "Almacen" };
            _categories.Setup(c => c.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new Category { Name = "Sin categorizar" }, pantry });
            _products.Setup(p => p.GetBrandCategoryCountsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<BrandCategoryCount> { new("Marolio", "Almacen", 10) });
            _options = new ImportOptions
            {
                CategoryRules = { new CategoryRuleOption { CategoryName = "Lácteos", Keywords = { "leche*" } } }
            };

            await CreateSut(new SourceRowDto(NewEan, NewEan, "PROD RARO 500 GR", "MAROLIO", 500, "gr", 900m))
                .RunAsync("SEPA");

            Assert.Equal(pantry.Id, Assert.Single(_addedProducts).CategoryId);
        }

        [Fact]
        public async Task Run_ConProductosNuevos_CategorizaLoQueQuedoSinCategoriaAlTerminar()
        {
            LatestPriceIs(1m, "1");
            _autoCategorizer.Setup(a => a.RunAsync(false, "import:SEPA", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AutoCategorizeResultDto());

            await CreateSut(new SourceRowDto(NewEan, NewEan, "PROD RARO 500 GR", "MAROLIO", 500, "gr", 900m))
                .RunAsync("SEPA");

            _autoCategorizer.Verify(a => a.RunAsync(false, "import:SEPA", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Run_SiFallaLaAutocategorizacion_LaCargaIgualTerminaBien()
        {
            LatestPriceIs(1m, "1");
            _autoCategorizer.Setup(a => a.RunAsync(It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("boom"));

            var result = await CreateSut(new SourceRowDto(NewEan, NewEan, "PROD RARO 500 GR", "MAROLIO", 500, "gr", 900m))
                .RunAsync("SEPA");

            Assert.Equal(1, result.ProductsCreated);
            Assert.Equal(ChanguitoApp.Domain.Enums.ImportRunStatus.Succeeded, _run!.RunStatus);
        }

        [Fact]
        public async Task Run_SinProductosNuevos_NoAutocategoriza()
        {
            LatestPriceIs(1m, "1");

            await CreateSut(Yerba(1000m)).RunAsync("SEPA");

            _autoCategorizer.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Run_SinEanYSinCoincidencia_QuedaSinAsociar()
        {
            LatestPriceIs(1m, "1");

            var result = await CreateSut(new SourceRowDto("INT-55", null, "PAN FRANCES", null, 1, "kg", 1800m))
                .RunAsync("SEPA");

            var rp = Assert.Single(_addedRetailProducts);
            Assert.Null(rp.ProductId);
            Assert.Equal(1800m, rp.RawPrice);
            Assert.Empty(_addedPrices);
            Assert.Empty(_addedProducts);
            Assert.Equal(1, result.Unmatched);
        }

        [Fact]
        public async Task Run_SinFilas_MarcaLaCorridaComoFallida()
        {
            var result = await CreateSut().RunAsync("SEPA");

            Assert.Equal(nameof(ImportRunStatus.Failed), result.RunStatus);
            Assert.NotNull(result.ErrorMessage);
        }

        [Fact]
        public async Task Run_MismaVersionQueLaUltimaExitosa_SalteaSinLeer()
        {
            _runs.Setup(r => r.GetLastSucceededAsync("SEPA", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ImportRun { Source = "SEPA", SourceVersion = "v1", RunStatus = ImportRunStatus.Succeeded });

            var sut = CreateSutWithVersion("v1", Yerba(100m));
            var result = await sut.RunAsync("SEPA");

            Assert.Equal(nameof(ImportRunStatus.Skipped), result.RunStatus);
            Assert.False(_source!.WasRead);
            Assert.Empty(_addedPrices);
        }

        [Fact]
        public async Task Run_MismaVersionConForce_CargaIgual()
        {
            LatestPriceIs(1m, "1");
            _runs.Setup(r => r.GetLastSucceededAsync("SEPA", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ImportRun { Source = "SEPA", SourceVersion = "v1", RunStatus = ImportRunStatus.Succeeded });

            var sut = CreateSutWithVersion("v1", Yerba(100m));
            var result = await sut.RunAsync("SEPA", force: true);

            Assert.True(_source!.WasRead);
            Assert.Equal(1, result.PricesCreated);
            Assert.Equal("v1", result.SourceVersion);
        }

        private sealed class FakeSource : IPriceSource
        {
            private readonly SourceBranchDto _branch;
            private readonly string? _version;
            public FakeSource(SourceBranchDto branch, string? version) { _branch = branch; _version = version; }
            public string Name => "SEPA";
            public bool WasRead { get; private set; }

            public Task<string?> GetVersionAsync(CancellationToken ct) => Task.FromResult(_version);

            public async IAsyncEnumerable<SourceBranchDto> ReadAsync([EnumeratorCancellation] CancellationToken ct)
            {
                await Task.Yield();
                WasRead = true;
                yield return _branch;
            }
        }
    }
}
