using ChanguitoApp.Application.DTOs.CustomCategory;
using ChanguitoApp.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Categorías personalizadas de cada usuario. La pertenencia (dueño o Admin)
    /// la valida el servicio.
    /// </summary>
    [ApiController]
    [Route("api/customcategories")]
    [Authorize]
    public class CustomCategoriesController : ControllerBase
    {
        private readonly ICustomCategoryService _service;

        public CustomCategoriesController(ICustomCategoryService service)
        {
            _service = service;
        }

        /// <summary>Lista las categorías propias; Admin ve todas.</summary>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Categorías encontradas.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<CustomCategoryResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<CustomCategoryResponseDto>>> GetAll(CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(ct));

        /// <summary>Obtiene una categoría propia o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador de la categoría.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Categoría encontrada.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">La categoría no existe.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(CustomCategoryResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CustomCategoryResponseDto>> GetById(Guid id, CancellationToken ct = default)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Crea una categoría personalizada para el usuario autenticado.</summary>
        /// <param name="dto">Datos de la nueva categoría.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="201">Categoría creada.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="409">Ya tiene una categoría con ese nombre.</response>
        [HttpPost]
        [ProducesResponseType(typeof(CustomCategoryResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CustomCategoryResponseDto>> Create(
            [FromBody] CreateCustomCategoryDto dto,
            CancellationToken ct = default)
        {
            var result = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Actualiza una categoría propia o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador de la categoría.</param>
        /// <param name="dto">Datos actualizados.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Categoría actualizada.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">La categoría no existe.</response>
        /// <response code="409">Ya tiene otra categoría con ese nombre.</response>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(CustomCategoryResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CustomCategoryResponseDto>> Update(
            Guid id,
            [FromBody] UpdateCustomCategoryDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Elimina lógicamente una categoría propia o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador de la categoría.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="204">Categoría eliminada.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">La categoría no existe.</response>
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
