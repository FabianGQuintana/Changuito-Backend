using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Reportes de precios. El usuario crea reportes y ve los suyos;
    /// Admin puede ver todos y resolverlos. La pertenencia la valida el servicio.
    /// </summary>
    [ApiController]
    [Route("api/reports")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _service;

        public ReportsController(IReportService service)
        {
            _service = service;
        }

        /// <summary>Lista los reportes propios; Admin ve todos.</summary>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Reportes encontrados.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<ReportResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<ReportResponseDto>>> GetAll(CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(ct));

        /// <summary>Obtiene un reporte propio o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador del reporte.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Reporte encontrado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">El reporte no existe.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ReportResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ReportResponseDto>> GetById(Guid id, CancellationToken ct = default)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Crea un reporte de precio para el usuario autenticado.</summary>
        /// <param name="dto">Datos del nuevo reporte.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="201">Reporte creado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="404">El precio reportado no existe.</response>
        [HttpPost]
        [ProducesResponseType(typeof(ReportResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ReportResponseDto>> Create(
            [FromBody] CreateReportDto dto,
            CancellationToken ct = default)
        {
            var result = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Resuelve un reporte. Solo Admin.</summary>
        /// <param name="id">Identificador del reporte.</param>
        /// <param name="dto">Datos de resolución.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Reporte actualizado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="404">El reporte no existe.</response>
        [HttpPut("{id:guid}")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(ReportResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ReportResponseDto>> Update(
            Guid id,
            [FromBody] UpdateReportDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Elimina lógicamente un reporte propio o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador del reporte.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="204">Reporte eliminado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">El reporte no existe.</response>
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
