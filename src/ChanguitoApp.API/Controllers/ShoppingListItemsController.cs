using ChanguitoApp.Application.DTOs.ShoppingListItem;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Ítems de las listas de compras. La pertenencia se valida por la lista padre
    /// y vive en el servicio.
    /// </summary>
    [ApiController]
    [Route("api/shoppinglistitems")]
    [Authorize]
    public class ShoppingListItemsController : ControllerBase
    {
        private readonly IShoppingListItemService _service;

        public ShoppingListItemsController(IShoppingListItemService service)
        {
            _service = service;
        }

        /// <summary>Lista todos los ítems. Solo Admin.</summary>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Ítems encontrados.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        [HttpGet]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(List<ShoppingListItemResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<ShoppingListItemResponseDto>>> GetAll(CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(ct));

        /// <summary>Obtiene un ítem propio o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador del ítem.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Ítem encontrado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño de la lista ni Admin.</response>
        /// <response code="404">El ítem no existe.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ShoppingListItemResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ShoppingListItemResponseDto>> GetById(
            Guid id,
            CancellationToken ct = default)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Lista los ítems de una lista propia o de Admin.</summary>
        /// <param name="shoppingListId">Identificador de la lista de compras.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Ítems encontrados.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño de la lista ni Admin.</response>
        /// <response code="404">La lista no existe.</response>
        [HttpGet("by-list/{shoppingListId:guid}")]
        [ProducesResponseType(typeof(List<ShoppingListItemResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<ShoppingListItemResponseDto>>> GetByList(
            Guid shoppingListId,
            CancellationToken ct = default)
            => Ok(await _service.GetByListAsync(shoppingListId, ct));

        /// <summary>Agrega un producto a una lista propia o de Admin.</summary>
        /// <param name="dto">Datos del nuevo ítem.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="201">Ítem creado o cantidad sumada.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño de la lista ni Admin.</response>
        /// <response code="404">La lista o el producto no existen.</response>
        [HttpPost]
        [ProducesResponseType(typeof(ShoppingListItemResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ShoppingListItemResponseDto>> Create(
            [FromBody] CreateShoppingListItemDto dto,
            CancellationToken ct = default)
        {
            var result = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Actualiza un ítem propio o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador del ítem.</param>
        /// <param name="dto">Datos actualizados.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Ítem actualizado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño de la lista ni Admin.</response>
        /// <response code="404">El ítem no existe.</response>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(ShoppingListItemResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ShoppingListItemResponseDto>> Update(
            Guid id,
            [FromBody] UpdateShoppingListItemDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Elimina lógicamente un ítem propio o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador del ítem.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="204">Ítem eliminado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño de la lista ni Admin.</response>
        /// <response code="404">El ítem no existe.</response>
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
