using ChanguitoApp.Application.DTOs.Report;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Reportes de precios. El usuario crea reportes y ve los suyos;
    /// Admin puede ver todos, consultar pendientes/historial y resolverlos creando un nuevo precio al aprobar.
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

        /// <summary>Lista los reportes propios; Admin ve todos con filtro por estado y paginación.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<ReportResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<ReportResponseDto>>> GetAll(
            [FromQuery] StatusReport? status = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(status, page, pageSize, ct));

        /// <summary>Lista la cola de reportes pendientes de revisión (más antiguos primero). Solo Admin.</summary>
        [HttpGet("pending")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(List<ReportResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<ReportResponseDto>>> GetPending(CancellationToken ct = default)
            => Ok(await _service.GetPendingAsync(ct));

        /// <summary>Lista el historial de reportes resueltos (aprobados y/o rechazados). Solo Admin.</summary>
        [HttpGet("history")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(List<ReportResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<ReportResponseDto>>> GetHistory(
            [FromQuery] StatusReport? status = null,
            CancellationToken ct = default)
            => Ok(await _service.GetHistoryAsync(status, ct));

        /// <summary>Obtiene un reporte propio o cualquiera si el solicitante es Admin.</summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ReportResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ReportResponseDto>> GetById(Guid id, CancellationToken ct = default)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Crea un reporte de precio para el usuario autenticado.</summary>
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

        /// <summary>Resuelve un reporte pendiente (aprobar crea un nuevo Price en transacción; rechazar solo registra resolución). Solo Admin.</summary>
        [HttpPut("{id:guid}")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(ReportResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ReportResponseDto>> Update(
            Guid id,
            [FromBody] UpdateReportDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Alias semántico para resolver un reporte pendiente. Solo Admin.</summary>
        [HttpPost("{id:guid}/resolve")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(ReportResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ReportResponseDto>> Resolve(
            Guid id,
            [FromBody] UpdateReportDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Resuelve un reporte pendiente (aprobar o rechazar). Solo Admin.</summary>
        [HttpPatch("{id:guid}/resolve")]
        [Authorize(Policy = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(ReportResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ReportResponseDto>> ResolvePatch(
            Guid id,
            [FromBody] UpdateReportDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Elimina lógicamente un reporte propio o cualquiera si el solicitante es Admin.</summary>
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
