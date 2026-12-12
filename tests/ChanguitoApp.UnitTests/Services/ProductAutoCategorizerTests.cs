using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Application.Import;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Services;
using ChanguitoApp.Domain.Entities;
using Microsoft.Extensions.Options;
using Moq;

namespace ChanguitoApp.UnitTests.Services
{
    public class ProductAutoCategorizerTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IProductRepository> _products = new();
        private readonly Mock<ICategoryRepository> _categories = new();

        private readonly Category _uncategorized = new() { Name = "Sin categorizar" };
        private readonly Category _dairy = new() { Name = "Lacteos" }; // sin tilde, como en la base real
        private readonly List<Category> _addedCategories = new();
        private List<ProductCategorySample> _samples = new();

        private readonly ImportOptions _options = new()
        {
            CategoryRules =
            {
                new CategoryRuleOption { CategoryName = "Lácteos", Keywords = { "leche*", "yogur*" } },
                new CategoryRuleOption { CategoryName = "Almacén", Keywords = { "arroz", "fideo*" } }
            }
        };

        public ProductAutoCategorizerTests()
        {
            _unitOfWork.SetupGet(u => u.Products).Returns(_products.Object);
            _unitOfWork.SetupGet(u => u.Categories).Returns(_categories.Object);

            _categories.Setup(c => c.GetByNameAsync("Sin categorizar", It.IsAny<CancellationToken>()))
                .ReturnsAsync(_uncategorized);
            _categories.Setup(c => c.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new[] { _uncategorized, _dairy });
            _categories.Setup(c => c.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
                .Callback<Category, CancellationToken>((c, _) => _addedCategories.Add(c))
                .ReturnsAsync((Category c, CancellationToken _) => c);
            _products.Setup(p => p.GetCategorizedSamplesAsync(_uncategorized.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _samples);
        }

        private ProductAutoCategorizer CreateSut() => new(_unitOfWork.Object, Options.Create(_options));

        #region Reglas, marca y palabras

        [Fact]
        public async Task AutoCategorize_DryRun_AgrupaPorCategoriaSinModificar()
        {
                        SetupCandidates("Leche Entera 1 L", "Yogur Frutilla", "Arroz Largo Fino", "Producto Raro");

            var result = await CreateSut().RunAsync(dryRun: true, "admin");

            Assert.True(result.DryRun);
            Assert.Equal(4, result.Evaluated);
            Assert.Equal(3, result.Categorized);
            Assert.Equal(1, result.StillUncategorized);

            var dairy = result.ByCategory[0];
            Assert.Equal("Lacteos", dairy.CategoryName); // la regla "Lácteos" usa la categoría existente sin tilde
            Assert.True(dairy.CategoryExists);
            Assert.Equal(2, dairy.Count);
            Assert.Equal(new[] { "Leche Entera 1 L", "Yogur Frutilla" }, dairy.Samples);

            var pantry = result.ByCategory[1];
            Assert.Equal("Almacén", pantry.CategoryName);
            Assert.False(pantry.CategoryExists);

            Assert.Empty(_addedCategories);
            _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
            _products.Verify(p => p.UpdateCategoryAsync(
                It.IsAny<ProductFilter>(), It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task AutoCategorize_Aplicado_CreaCategoriasFaltantesYMueveEnTransaccion()
        {
            var adminId = "admin";
            var candidates = SetupCandidates("Leche Entera 1 L", "Arroz Largo Fino", "Fideos Tallarin");
            _products.Setup(p => p.UpdateCategoryAsync(
                    It.IsAny<ProductFilter>(), It.IsAny<Guid>(), adminId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProductFilter f, Guid _, string? _, CancellationToken _) => f.Ids!.Count);

            var result = await CreateSut().RunAsync(dryRun: false, "admin");

            var created = Assert.Single(_addedCategories);
            Assert.Equal("Almacén", created.Name);

            _products.Verify(p => p.UpdateCategoryAsync(
                It.Is<ProductFilter>(f => f.CategoryId == _uncategorized.Id && f.Ids!.Count == 1 && f.Ids.Contains(candidates[0].Id)),
                _dairy.Id, adminId, It.IsAny<CancellationToken>()), Times.Once);
            _products.Verify(p => p.UpdateCategoryAsync(
                It.Is<ProductFilter>(f => f.CategoryId == _uncategorized.Id && f.Ids!.Count == 2),
                created.Id, adminId, It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

            Assert.Equal(3, result.Categorized);
            Assert.Equal(0, result.StillUncategorized);
        }

        [Fact]
        public async Task AutoCategorize_SiFallaUnUpdate_HaceRollback()
        {
                        SetupCandidates("Leche Entera 1 L");
            _products.Setup(p => p.UpdateCategoryAsync(
                    It.IsAny<ProductFilter>(), It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("boom"));

            await Assert.ThrowsAsync<InvalidOperationException>(() => CreateSut().RunAsync(dryRun: false, "admin"));

            _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task AutoCategorize_SinReglas_NoEvaluaNada()
        {
                        _options.CategoryRules.Clear();
            _options.BrandInference.Enabled = false;
            _options.WordInference.Enabled = false;

            var result = await CreateSut().RunAsync(dryRun: false, "admin");

            Assert.Equal(0, result.Evaluated);
            _products.Verify(p => p.GetClassificationCandidatesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task AutoCategorize_SinReglaQueCoincida_UsaLaCategoriaDominanteDeLaMarca()
        {
                        _options.BrandInference.MinProducts = 3;
            // En la base, Listerine ya tiene 2 productos en Lacteos (dato de ejemplo) y uno más lo clasifica una regla ahora
            _samples = new() { new("Uno", "Listerine", "Lacteos"), new("Dos", "Listerine", "Lacteos") };
            var candidates = new List<ProductClassificationCandidate>
            {
                new(Guid.NewGuid(), "Leche Listerine", "Listerine"),
                new(Guid.NewGuid(), "List Cui Tot Int 250", "Listerine"),
                new(Guid.NewGuid(), "Producto Raro", "Otra Marca")
            };
            _products.Setup(p => p.GetClassificationCandidatesAsync(_uncategorized.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(candidates);

            var result = await CreateSut().RunAsync(dryRun: true, "admin");

            var group = Assert.Single(result.ByCategory);
            Assert.Equal("Lacteos", group.CategoryName);
            Assert.Equal(2, group.Count);
            Assert.Equal(1, group.InferredByBrand);
            Assert.Equal(1, result.InferredByBrand);
            Assert.Equal(1, result.StillUncategorized);
        }


        [Fact]
        public async Task SinReglaNiMarca_UsaLasPalabrasDelNombreDeProductosYaCategorizados()
        {
            _options.WordInference.MinOccurrences = 3;
            _samples = Enumerable.Range(1, 3)
                .Select(i => new ProductCategorySample($"Mozzarella Sin Lactosa {i}", $"Marca {i}", "Lacteos"))
                .ToList();
            SetupCandidates("Mozzarell Barra Lactosa Cero", "Algo Sin Pistas");

            var result = await CreateSut().RunAsync(dryRun: true, "admin");

            var group = Assert.Single(result.ByCategory);
            Assert.Equal("Lacteos", group.CategoryName);
            Assert.Equal(1, group.InferredByWords);
            Assert.Equal(1, result.InferredByWords);
            Assert.Equal(1, result.StillUncategorized);
        }

        [Fact]
        public async Task SinCategoriaSinCategorizar_NoHaceNada()
        {
            _categories.Setup(c => c.GetByNameAsync("Sin categorizar", It.IsAny<CancellationToken>()))
                .ReturnsAsync((Category?)null);

            var result = await CreateSut().RunAsync(dryRun: false, "admin");

            Assert.Equal(0, result.Evaluated);
        }

        #endregion

        private List<ProductClassificationCandidate> SetupCandidates(params string[] names)
        {
            var candidates = names.Select(n => new ProductClassificationCandidate(Guid.NewGuid(), n, "Sin marca")).ToList();
            _products.Setup(p => p.GetClassificationCandidatesAsync(_uncategorized.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(candidates);
            return candidates;
        }
    }
}
