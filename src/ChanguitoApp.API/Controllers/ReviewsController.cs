using ChanguitoApp.Application.DTOs.Review;
using ChanguitoApp.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Reseñas de comercios. Cada usuario gestiona las suyas; Admin puede gestionar todas.
    /// La pertenencia la valida el servicio.
    /// </summary>
    [ApiController]
    [Route("api/reviews")]
    [Authorize]
    public class ReviewsController : ControllerBase
    {
        private readonly IReviewService _service;

        public ReviewsController(IReviewService service)
        {
            _service = service;
        }

        /// <summary>Lista las reseñas propias; Admin ve todas.</summary>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Reseñas encontradas.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<ReviewResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<ReviewResponseDto>>> GetAll(CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(ct));

        /// <summary>Obtiene una reseña propia o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador de la reseña.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Reseña encontrada.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">La reseña no existe.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ReviewResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ReviewResponseDto>> GetById(Guid id, CancellationToken ct = default)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Crea una reseña para el usuario autenticado.</summary>
        /// <param name="dto">Datos de la nueva reseña.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="201">Reseña creada.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="404">El comercio indicado no existe.</response>
        /// <response code="409">El usuario ya reseñó ese comercio.</response>
        [HttpPost]
        [ProducesResponseType(typeof(ReviewResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ReviewResponseDto>> Create(
            [FromBody] CreateReviewDto dto,
            CancellationToken ct = default)
        {
            var result = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Actualiza una reseña propia o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador de la reseña.</param>
        /// <param name="dto">Datos actualizados.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Reseña actualizada.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">La reseña no existe.</response>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(ReviewResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ReviewResponseDto>> Update(
            Guid id,
            [FromBody] UpdateReviewDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Elimina lógicamente una reseña propia o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador de la reseña.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="204">Reseña eliminada.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el dueño ni Admin.</response>
        /// <response code="404">La reseña no existe.</response>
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
