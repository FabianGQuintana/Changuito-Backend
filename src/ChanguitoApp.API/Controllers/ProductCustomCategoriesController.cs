using ChanguitoApp.Application.DTOs.ProductCustomCategory;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Vínculos entre productos y categorías personalizadas.
    /// El dueño de la categoría gestiona sus vínculos; Admin puede ver todos.
    /// La pertenencia la valida el servicio.
    /// </summary>
    [ApiController]
    [Route("api/productcustomcategories")]
    [Authorize]
    public class ProductCustomCategoriesController : ControllerBase
    {
        private readonly IProductCustomCategoryService _service;

        public ProductCustomCategoriesController(IProductCustomCategoryService service)
        {
            _service = service;
        }

        /// <summary>Lista todos los vínculos. Solo Admin.</summary>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Vínculos encontrados.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        [HttpGet]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(List<ProductCustomCategoryResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<ProductCustomCategoryResponseDto>>> GetAll(CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(ct));

        /// <summary>Obtiene un vínculo propio o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador del vínculo.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Vínculo encontrado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño de la categoría ni Admin.</response>
        /// <response code="404">El vínculo no existe.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ProductCustomCategoryResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductCustomCategoryResponseDto>> GetById(
            Guid id,
            CancellationToken ct = default)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Lista los vínculos de una categoría personalizada propia o de Admin.</summary>
        /// <param name="customCategoryId">Identificador de la categoría personalizada.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Vínculos encontrados.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño de la categoría ni Admin.</response>
        /// <response code="404">La categoría no existe.</response>
        [HttpGet("by-category/{customCategoryId:guid}")]
        [ProducesResponseType(typeof(List<ProductCustomCategoryResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<ProductCustomCategoryResponseDto>>> GetByCategory(
            Guid customCategoryId,
            CancellationToken ct = default)
            => Ok(await _service.GetByCategoryAsync(customCategoryId, ct));

        /// <summary>Lista los vínculos de un producto. Solo Admin.</summary>
        /// <param name="productId">Identificador del producto.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Vínculos encontrados.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        [HttpGet("by-product/{productId:guid}")]
        [ProducesResponseType(typeof(List<ProductCustomCategoryResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<ProductCustomCategoryResponseDto>>> GetByProduct(
            Guid productId,
            CancellationToken ct = default)
            => Ok(await _service.GetByProductAsync(productId, ct));

        /// <summary>Agrega un producto a una categoría personalizada propia o de Admin.</summary>
        /// <param name="dto">Datos del vínculo.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="201">Vínculo creado o restaurado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño de la categoría ni Admin.</response>
        /// <response code="404">La categoría o el producto no existen.</response>
        /// <response code="409">El producto ya pertenece a esa categoría.</response>
        [HttpPost]
        [ProducesResponseType(typeof(ProductCustomCategoryResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ProductCustomCategoryResponseDto>> Create(
            [FromBody] CreateProductCustomCategoryDto dto,
            CancellationToken ct = default)
        {
            var result = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Elimina lógicamente un vínculo propio o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador del vínculo.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="204">Vínculo eliminado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño de la categoría ni Admin.</response>
        /// <response code="404">El vínculo no existe.</response>
        [HttpDelete("{id:guid}")]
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
