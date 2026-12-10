using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Gestión de productos. La lectura requiere autenticación;
    /// las escrituras son exclusivas del rol Admin.
    /// </summary>
    [ApiController]
    [Route("api/products")]
    [Authorize]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _service;

        public ProductsController(IProductService service)
        {
            _service = service;
        }

        /// <summary>Lista todos los productos activos.</summary>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Productos encontrados.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<ProductResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<ProductResponseDto>>> GetAll(CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(ct));

        /// <summary>Obtiene un producto por su identificador.</summary>
        /// <param name="id">Identificador del producto.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Producto encontrado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="404">El producto no existe.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ProductResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductResponseDto>> GetById(Guid id, CancellationToken ct = default)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Crea un producto. Solo Admin.</summary>
        /// <param name="dto">Datos del nuevo producto.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="201">Producto creado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="404">La categoría indicada no existe.</response>
        /// <response code="409">Ya existe un producto con ese nombre y marca.</response>
        [HttpPost]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(ProductResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ProductResponseDto>> Create(
            [FromBody] CreateProductDto dto,
            CancellationToken ct = default)
        {
            var result = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Actualiza un producto. Solo Admin.</summary>
        /// <param name="id">Identificador del producto.</param>
        /// <param name="dto">Datos actualizados.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Producto actualizado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="404">El producto o la categoría no existen.</response>
        /// <response code="409">Ya existe otro producto con ese nombre y marca.</response>
        [HttpPut("{id:guid}")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(ProductResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ProductResponseDto>> Update(
            Guid id,
            [FromBody] UpdateProductDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Elimina lógicamente un producto. Solo Admin.</summary>
        /// <param name="id">Identificador del producto.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="204">Producto eliminado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="404">El producto no existe.</response>
        [HttpDelete("{id:guid}")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
        {
            await _service.DeleteAsync(id, ct);
            return NoContent();
        }
    }
}
