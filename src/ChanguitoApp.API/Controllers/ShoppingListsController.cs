using ChanguitoApp.Application.DTOs.ShoppingList;
using ChanguitoApp.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Listas de compras. Cada usuario gestiona las suyas; Admin puede gestionar todas.
    /// La pertenencia la valida el servicio.
    /// </summary>
    [ApiController]
    [Route("api/shoppinglists")]
    [Authorize]
    public class ShoppingListsController : ControllerBase
    {
        private readonly IShoppingListService _service;

        public ShoppingListsController(IShoppingListService service)
        {
            _service = service;
        }

        /// <summary>Lista las listas propias; Admin ve todas.</summary>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Listas encontradas.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<ShoppingListResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<ShoppingListResponseDto>>> GetAll(CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(ct));

        /// <summary>Obtiene una lista propia o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador de la lista.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Lista encontrada.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">La lista no existe.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ShoppingListResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ShoppingListResponseDto>> GetById(Guid id, CancellationToken ct = default)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Crea una lista de compras para el usuario autenticado.</summary>
        /// <param name="dto">Datos de la nueva lista.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="201">Lista creada.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="409">Ya tiene una lista con ese nombre.</response>
        [HttpPost]
        [ProducesResponseType(typeof(ShoppingListResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ShoppingListResponseDto>> Create(
            [FromBody] CreateShoppingListDto dto,
            CancellationToken ct = default)
        {
            var result = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Actualiza una lista propia o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador de la lista.</param>
        /// <param name="dto">Datos actualizados.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Lista actualizada.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">La lista no existe.</response>
        /// <response code="409">Ya tiene otra lista con ese nombre.</response>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(ShoppingListResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ShoppingListResponseDto>> Update(
            Guid id,
            [FromBody] UpdateShoppingListDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Elimina lógicamente una lista propia o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador de la lista.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="204">Lista eliminada.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">La lista no existe.</response>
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
