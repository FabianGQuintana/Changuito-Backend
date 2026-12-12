using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Application.Import;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Services;
using ChanguitoApp.Application.Validators.Product;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using Microsoft.Extensions.Options;
using Moq;
using AppValidationException = ChanguitoApp.Application.Common.Exceptions.ValidationException;

namespace ChanguitoApp.UnitTests.Services
{
    public class ProductServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IProductRepository> _products = new();
        private readonly Mock<ICategoryRepository> _categories = new();
        private readonly Mock<ICurrentUserService> _currentUser = new();
        private readonly Mock<IProductAutoCategorizer> _autoCategorizer = new();

        private readonly Category _uncategorized = new() { Name = "Sin categorizar" };
        private readonly Category _dairy = new() { Name = "Lacteos" }; // sin tilde, como en la base real
        private readonly List<Category> _addedCategories = new();

        private readonly ImportOptions _options = new()
        {
            CategoryRules =
            {
                new CategoryRuleOption { CategoryName = "Lácteos", Keywords = { "leche*", "yogur*" } },
                new CategoryRuleOption { CategoryName = "Almacén", Keywords = { "arroz", "fideo*" } }
            }
        };

        public ProductServiceTests()
        {
            _unitOfWork.SetupGet(u => u.Products).Returns(_products.Object);
            _unitOfWork.SetupGet(u => u.Categories).Returns(_categories.Object);

            _categories.Setup(c => c.GetByNameAsync("Sin categorizar", It.IsAny<CancellationToken>()))
                .ReturnsAsync(_uncategorized);
            _categories.Setup(c => c.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new[] { _uncategorized, _dairy });
            _categories.Setup(c => c.GetByIdAsync(_dairy.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(_dairy);
            _categories.Setup(c => c.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
                .Callback<Category, CancellationToken>((c, _) => _addedCategories.Add(c))
                .ReturnsAsync((Category c, CancellationToken _) => c);

            _products.Setup(p => p.GetBrandCategoryCountsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<BrandCategoryCount>());
            _products.Setup(p => p.SearchProjectedAsync(
                    It.IsAny<ProductFilter>(),
                    It.IsAny<System.Linq.Expressions.Expression<Func<Product, ProductResponseDto>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<ProductResponseDto>());
        }

        private ProductService CreateSut() => new(
            _unitOfWork.Object,
            Mock.Of<FluentValidation.IValidator<CreateProductDto>>(),
            Mock.Of<FluentValidation.IValidator<UpdateProductDto>>(),
            new BulkCategorizeProductsDtoValidator(),
            _currentUser.Object,
            _autoCategorizer.Object,
            Options.Create(_options));

        #region GetAll con filtros

        [Fact]
        public async Task GetAll_ConFiltros_LosPasaAlRepositorio()
        {
            var categoryId = Guid.NewGuid();

            await CreateSut().GetAllAsync(new ProductQueryDto { Search = "leche", Brand = "Sancor", CategoryId = categoryId });

            _products.Verify(p => p.SearchProjectedAsync(
                It.Is<ProductFilter>(f => f.Search == "leche" && f.Brand == "Sancor" && f.CategoryId == categoryId && f.Ids == null),
                It.IsAny<System.Linq.Expressions.Expression<Func<Product, ProductResponseDto>>>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetAll_SoloSinCategorizar_FiltraPorEsaCategoria()
        {
            await CreateSut().GetAllAsync(new ProductQueryDto { UncategorizedOnly = true });

            _products.Verify(p => p.SearchProjectedAsync(
                It.Is<ProductFilter>(f => f.CategoryId == _uncategorized.Id),
                It.IsAny<System.Linq.Expressions.Expression<Func<Product, ProductResponseDto>>>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetAll_SinCategorizarYOtraCategoria_DevuelveVacioSinConsultar()
        {
            var result = await CreateSut().GetAllAsync(
                new ProductQueryDto { UncategorizedOnly = true, CategoryId = _dairy.Id });

            Assert.Empty(result);
            _products.Verify(p => p.SearchProjectedAsync(
                It.IsAny<ProductFilter>(),
                It.IsAny<System.Linq.Expressions.Expression<Func<Product, ProductResponseDto>>>(),
                It.IsAny<CancellationToken>()), Times.Never);
        }

        #endregion

        #region Categorización masiva

        [Fact]
        public async Task BulkCategorize_SinAdmin_Falla()
        {
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(Guid.NewGuid());

            await Assert.ThrowsAsync<ForbiddenException>(() => CreateSut().BulkCategorizeAsync(
                new BulkCategorizeProductsDto { CategoryId = _dairy.Id, NameContains = "leche" }));
        }

        [Fact]
        public async Task BulkCategorize_SinCriterios_EsInvalido()
        {
            SetupAdmin();

            await Assert.ThrowsAsync<AppValidationException>(() => CreateSut().BulkCategorizeAsync(
                new BulkCategorizeProductsDto { CategoryId = _dairy.Id }));
        }

        [Fact]
        public async Task BulkCategorize_CategoriaInexistente_Devuelve404()
        {
            SetupAdmin();

            await Assert.ThrowsAsync<NotFoundException>(() => CreateSut().BulkCategorizeAsync(
                new BulkCategorizeProductsDto { CategoryId = Guid.NewGuid(), NameContains = "leche" }));
        }

        [Fact]
        public async Task BulkCategorize_DryRun_CuentaPeroNoActualiza()
        {
            SetupAdmin();
            _products.Setup(p => p.CountAsync(It.IsAny<ProductFilter>(), It.IsAny<CancellationToken>())).ReturnsAsync(12);

            var result = await CreateSut().BulkCategorizeAsync(new BulkCategorizeProductsDto
            {
                CategoryId = _dairy.Id,
                NameContains = "leche",
                OnlyUncategorized = true,
                DryRun = true
            });

            Assert.True(result.DryRun);
            Assert.Equal(12, result.Matched);
            Assert.Equal(0, result.Updated);
            Assert.Equal("Lacteos", result.CategoryName);
            _products.Verify(p => p.CountAsync(
                It.Is<ProductFilter>(f => f.Search == "leche" && f.CategoryId == _uncategorized.Id),
                It.IsAny<CancellationToken>()), Times.Once);
            _products.Verify(p => p.UpdateCategoryAsync(
                It.IsAny<ProductFilter>(), It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task BulkCategorize_PorIds_ActualizaYRegistraAlAdmin()
        {
            var adminId = SetupAdmin();
            var ids = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
            _products.Setup(p => p.CountAsync(It.IsAny<ProductFilter>(), It.IsAny<CancellationToken>())).ReturnsAsync(2);
            _products.Setup(p => p.UpdateCategoryAsync(
                    It.IsAny<ProductFilter>(), _dairy.Id, adminId.ToString(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var result = await CreateSut().BulkCategorizeAsync(new BulkCategorizeProductsDto
            {
                CategoryId = _dairy.Id,
                ProductIds = ids.Concat(ids).ToList() // los duplicados se ignoran
            });

            Assert.Equal(2, result.Matched);
            Assert.Equal(1, result.Updated);
            _products.Verify(p => p.UpdateCategoryAsync(
                It.Is<ProductFilter>(f => f.Ids!.Count == 2 && f.CategoryId == null),
                _dairy.Id, adminId.ToString(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task BulkCategorize_SoloSinCategorizarSinEsaCategoria_NoHaceNada()
        {
            SetupAdmin();
            _categories.Setup(c => c.GetByNameAsync("Sin categorizar", It.IsAny<CancellationToken>()))
                .ReturnsAsync((Category?)null);

            var result = await CreateSut().BulkCategorizeAsync(
                new BulkCategorizeProductsDto { CategoryId = _dairy.Id, OnlyUncategorized = true });

            Assert.Equal(0, result.Matched);
            _products.Verify(p => p.CountAsync(It.IsAny<ProductFilter>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        #endregion

        #region Autocategorización

        [Fact]
        public async Task AutoCategorize_ExigeAdminYDelegaRegistrandoAlAdmin()
        {
            var adminId = SetupAdmin();
            var expected = new AutoCategorizeResultDto { DryRun = true };
            _autoCategorizer.Setup(a => a.RunAsync(true, adminId.ToString(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(expected);

            Assert.Same(expected, await CreateSut().AutoCategorizeAsync(dryRun: true));
        }

        [Fact]
        public async Task AutoCategorize_SinAdmin_Falla()
        {
            await Assert.ThrowsAsync<UnauthorizedException>(() => CreateSut().AutoCategorizeAsync(dryRun: true));
            _autoCategorizer.VerifyNoOtherCalls();
        }

        #endregion

        private List<ProductClassificationCandidate> SetupCandidates(params string[] names)
        {
            var candidates = names.Select(n => new ProductClassificationCandidate(Guid.NewGuid(), n, "Sin marca")).ToList();
            _products.Setup(p => p.GetClassificationCandidatesAsync(_uncategorized.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(candidates);
            return candidates;
        }

        private Guid SetupAdmin()
        {
            var adminId = Guid.NewGuid();
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(adminId);
            _currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(true);
            return adminId;
        }
    }
}
