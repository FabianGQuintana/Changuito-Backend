using ChanguitoApp.API.Controllers;
using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Application.Interfaces.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChanguitoApp.UnitTests.Controllers
{
    public class ProductsControllerTests
    {
        private readonly Mock<IProductService> _service = new();
        private readonly ProductsController _sut;

        public ProductsControllerTests()
        {
            _sut = new ProductsController(_service.Object);
        }

        [Fact]
        public async Task GetAll_Devuelve200ConLaLista()
        {
            var products = new List<ProductResponseDto> { BuildResponse(Guid.NewGuid()) };
            _service
                .Setup(s => s.GetAllAsync(It.IsAny<ProductQueryDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(products);

            var result = await _sut.GetAll();

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
            Assert.Same(products, okResult.Value);
        }

        [Fact]
        public async Task GetAll_PasaLosFiltrosAlServicio()
        {
            var query = new ProductQueryDto { Search = "leche", UncategorizedOnly = true };
            _service
                .Setup(s => s.GetAllAsync(query, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<ProductResponseDto>());

            var result = await _sut.GetAll(query);

            Assert.IsType<OkObjectResult>(result.Result);
            _service.Verify(s => s.GetAllAsync(query, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task BulkCategorize_Devuelve200ConElResultado()
        {
            var dto = new BulkCategorizeProductsDto { CategoryId = Guid.NewGuid(), NameContains = "leche" };
            var expected = new BulkCategorizeResultDto { CategoryId = dto.CategoryId, Matched = 3, Updated = 3 };
            _service
                .Setup(s => s.BulkCategorizeAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expected);

            var result = await _sut.BulkCategorize(dto);

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Same(expected, okResult.Value);
        }

        [Fact]
        public async Task AutoCategorize_PorDefectoEsDryRun()
        {
            var expected = new AutoCategorizeResultDto { DryRun = true };
            _service
                .Setup(s => s.AutoCategorizeAsync(true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expected);

            var result = await _sut.AutoCategorize();

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Same(expected, okResult.Value);
        }

        [Fact]
        public async Task GetById_Devuelve200ConElProducto()
        {
            var product = BuildResponse(Guid.NewGuid());
            _service
                .Setup(s => s.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);

            var result = await _sut.GetById(product.Id);

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Same(product, okResult.Value);
        }

        [Fact]
        public async Task Create_Devuelve201ConCreatedAtAction()
        {
            var dto = new CreateProductDto
            {
                Name = "Leche",
                Brand = "La Serenísima",
                UnitOfMeasurement = "1L",
                Image = "https://example.com/leche.png",
                CategoryId = Guid.NewGuid()
            };
            var product = BuildResponse(Guid.NewGuid());
            _service
                .Setup(s => s.CreateAsync(dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);

            var result = await _sut.Create(dto);

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
            Assert.Equal(nameof(ProductsController.GetById), created.ActionName);
            Assert.Equal(product.Id, created.RouteValues!["id"]);
            Assert.Same(product, created.Value);
        }

        [Fact]
        public async Task Update_Devuelve200ConElProductoActualizado()
        {
            var id = Guid.NewGuid();
            var dto = new UpdateProductDto
            {
                Name = "Leche",
                Brand = "La Serenísima",
                UnitOfMeasurement = "1L",
                Image = "https://example.com/leche.png",
                CategoryId = Guid.NewGuid()
            };
            var product = BuildResponse(id);
            _service
                .Setup(s => s.UpdateAsync(id, dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);

            var result = await _sut.Update(id, dto);

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Same(product, okResult.Value);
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

        private static ProductResponseDto BuildResponse(Guid id) => new()
        {
            Id = id,
            Name = "Leche",
            Brand = "La Serenísima",
            UnitOfMeasurement = "1L",
            Image = "https://example.com/leche.png",
            CategoryId = Guid.NewGuid(),
            CategoryName = "Lácteos"
        };
    }
}
