using ChanguitoApp.Application.DTOs.Comparison;
using ChanguitoApp.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Comparador de listas de compras entre comercios: total, cobertura y faltantes por comercio.
    /// </summary>
    [ApiController]
    [Authorize]
    public class ComparisonsController : ControllerBase
    {
        private readonly IComparisonService _service;

        public ComparisonsController(IComparisonService service)
        {
            _service = service;
        }

        /// <summary>Compara una lista de compras guardada. Solo su dueño o un Admin.</summary>
        /// <param name="id">Identificador de la lista de compras.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Comparación por comercio.</response>
        /// <response code="400">La lista no tiene productos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">La lista es de otro usuario.</response>
        /// <response code="404">La lista no existe.</response>
        [HttpGet("api/shoppinglists/{id:guid}/comparison")]
        [ProducesResponseType(typeof(ComparisonResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ComparisonResultDto>> CompareShoppingList(Guid id, CancellationToken ct = default)
            => Ok(await _service.CompareShoppingListAsync(id, ct));

        /// <summary>Compara una lista armada en el momento, sin guardarla.</summary>
        /// <param name="dto">Productos y cantidades.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Comparación por comercio.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        [HttpPost("api/comparisons")]
        [ProducesResponseType(typeof(ComparisonResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<ComparisonResultDto>> Compare(
            [FromBody] CompareListDto dto,
            CancellationToken ct = default)
            => Ok(await _service.CompareAsync(dto, ct));
    }
}
