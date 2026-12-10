using ChanguitoApp.Application.DTOs.Import;
using ChanguitoApp.Application.Interfaces.Import;
using ChanguitoApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Cargas automáticas de productos y precios (RF-30, RF-42). Exclusivo del rol Admin.
    /// </summary>
    [ApiController]
    [Route("api/imports")]
    [Authorize(Policy = nameof(UserRole.Admin))]
    public class ImportsController : ControllerBase
    {
        private readonly IImportService _service;

        public ImportsController(IImportService service)
        {
            _service = service;
        }

        /// <summary>Pide una carga ahora (corre en segundo plano). Por ahora la única fuente es "sepa".</summary>
        /// <param name="source">Fuente a cargar, ej. "sepa".</param>
        /// <param name="force">Si es true, carga aunque el archivo de la fuente no haya cambiado.</param>
        /// <response code="202">Carga encolada.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="404">La fuente no existe.</response>
        /// <response code="409">Ya hay una carga pendiente de esa fuente.</response>
        [HttpPost("{source}/run")]
        [ProducesResponseType(typeof(ImportEnqueuedDto), StatusCodes.Status202Accepted)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public ActionResult<ImportEnqueuedDto> Run(string source, [FromQuery] bool force = false)
            => Accepted(_service.Enqueue(source, force));

        /// <summary>Últimas corridas con sus contadores y errores.</summary>
        /// <param name="take">Cantidad de corridas (1 a 100).</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Corridas encontradas.</response>
        [HttpGet("runs")]
        [ProducesResponseType(typeof(List<ImportRunResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<ImportRunResponseDto>>> GetRuns(
            [FromQuery] int take = 20,
            CancellationToken ct = default)
            => Ok(await _service.GetRunsAsync(take, ct));

        /// <summary>Productos de los comercios que no se pudieron asociar a un producto de Changuito.</summary>
        /// <param name="retailId">Filtra por comercio (opcional).</param>
        /// <param name="take">Cantidad máxima (1 a 500).</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Productos sin asociar.</response>
        [HttpGet("unmatched")]
        [ProducesResponseType(typeof(List<UnmatchedRetailProductDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<UnmatchedRetailProductDto>>> GetUnmatched(
            [FromQuery] Guid? retailId,
            [FromQuery] int take = 100,
            CancellationToken ct = default)
            => Ok(await _service.GetUnmatchedAsync(retailId, take, ct));

        /// <summary>Asocia un producto de un comercio a un producto existente de Changuito.</summary>
        /// <param name="id">Identificador del producto del comercio (RetailProduct).</param>
        /// <param name="dto">Producto de Changuito al que se asocia.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Asociado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="404">No existe el producto del comercio o el producto destino.</response>
        [HttpPatch("unmatched/{id:guid}")]
        [ProducesResponseType(typeof(UnmatchedRetailProductDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UnmatchedRetailProductDto>> Link(
            Guid id,
            [FromBody] LinkRetailProductDto dto,
            CancellationToken ct = default)
            => Ok(await _service.LinkAsync(id, dto, ct));
    }
}
