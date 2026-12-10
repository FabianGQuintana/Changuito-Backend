using ChanguitoApp.Application.DTOs.Retail;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Gestión de comercios (retails). La lectura requiere autenticación;
    /// las escrituras son exclusivas del rol Admin.
    /// </summary>
    [ApiController]
    [Route("api/retails")]
    [Authorize]
    public class RetailsController : ControllerBase
    {
        private readonly IRetailService _service;

        public RetailsController(IRetailService service)
        {
            _service = service;
        }

        /// <summary>Lista todos los comercios activos.</summary>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Comercios encontrados.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<RetailResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<RetailResponseDto>>> GetAll(CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(ct));

        /// <summary>Comercios con coordenadas para dibujar en el mapa (un elemento por dirección).</summary>
        /// <param name="chain">Filtra por cadena, ej. "Carrefour" (opcional).</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Marcadores del mapa.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        [HttpGet("map")]
        [ProducesResponseType(typeof(List<RetailMapDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<RetailMapDto>>> GetMap(
            [FromQuery] string? chain,
            CancellationToken ct = default)
            => Ok(await _service.GetMapAsync(chain, ct));

        /// <summary>Obtiene un comercio por su identificador.</summary>
        /// <param name="id">Identificador del comercio.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Comercio encontrado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="404">El comercio no existe.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(RetailResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<RetailResponseDto>> GetById(Guid id, CancellationToken ct = default)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Crea un comercio. Solo Admin.</summary>
        /// <param name="dto">Datos del nuevo comercio.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="201">Comercio creado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="409">Ya existe un comercio con ese nombre en esa zona.</response>
        [HttpPost]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(RetailResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<RetailResponseDto>> Create(
            [FromBody] CreateRetailDto dto,
            CancellationToken ct = default)
        {
            var result = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Actualiza un comercio. Solo Admin.</summary>
        /// <param name="id">Identificador del comercio.</param>
        /// <param name="dto">Datos actualizados.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Comercio actualizado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="404">El comercio no existe.</response>
        /// <response code="409">Ya existe otro comercio con ese nombre en esa zona.</response>
        [HttpPut("{id:guid}")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(RetailResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<RetailResponseDto>> Update(
            Guid id,
            [FromBody] UpdateRetailDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Elimina lógicamente un comercio. Solo Admin.</summary>
        /// <param name="id">Identificador del comercio.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="204">Comercio eliminado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="404">El comercio no existe.</response>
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
