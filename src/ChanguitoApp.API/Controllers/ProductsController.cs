using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Gestión de productos. La lectura es libre (sin sesión);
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

        /// <summary>Lista los productos activos, con filtros opcionales.</summary>
        /// <param name="query">Filtros: texto en el nombre (o EAN exacto), marca, categoría o solo sin categorizar.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Productos encontrados.</response>
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(List<ProductResponseDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<ProductResponseDto>>> GetAll(
            [FromQuery] ProductQueryDto? query = null,
            CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(query ?? new ProductQueryDto(), ct));

        /// <summary>Obtiene un producto por su identificador.</summary>
        /// <param name="id">Identificador del producto.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Producto encontrado.</response>
        /// <response code="404">El producto no existe.</response>
        [HttpGet("{id:guid}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ProductResponseDto), StatusCodes.Status200OK)]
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

        /// <summary>Cambia la categoría de muchos productos a la vez (por Ids y/o filtro). Solo Admin.</summary>
        /// <param name="dto">Categoría destino, criterios y si es una simulación (DryRun).</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Resultado con la cantidad de productos que coinciden y los actualizados.</response>
        /// <response code="400">Datos inválidos o sin ningún criterio.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="404">La categoría destino no existe.</response>
        [HttpPost("bulk-categorize")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(BulkCategorizeResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BulkCategorizeResultDto>> BulkCategorize(
            [FromBody] BulkCategorizeProductsDto dto,
            CancellationToken ct = default)
            => Ok(await _service.BulkCategorizeAsync(dto, ct));

        /// <summary>
        /// Re-clasifica los productos que siguen en "Sin categorizar" con las reglas de
        /// <c>Import:CategoryRules</c>. Solo Admin.
        /// </summary>
        /// <param name="dryRun">Si es true (por defecto) solo informa qué haría, sin modificar nada.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Resumen por categoría.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        [HttpPost("auto-categorize")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(AutoCategorizeResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<AutoCategorizeResultDto>> AutoCategorize(
            [FromQuery] bool dryRun = true,
            CancellationToken ct = default)
            => Ok(await _service.AutoCategorizeAsync(dryRun, ct));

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
