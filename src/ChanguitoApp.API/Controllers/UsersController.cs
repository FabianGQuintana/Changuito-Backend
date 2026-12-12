using ChanguitoApp.Application.DTOs.User;
using ChanguitoApp.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Gestión de usuarios. El listado y el alta son exclusivos de Admin;
    /// cada usuario puede consultar, editar y eliminar su propio perfil.
    /// La validación de pertenencia vive en el servicio.
    /// </summary>
    [ApiController]
    [Route("api/users")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _service;

        public UsersController(IUserService service)
        {
            _service = service;
        }

        /// <summary>Lista todos los usuarios. Solo Admin.</summary>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Usuarios encontrados.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<UserResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<UserResponseDto>>> GetAll(CancellationToken ct = default)
            => Ok(await _service.GetAllAsync(ct));

        /// <summary>Obtiene un usuario propio o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador del usuario.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Usuario encontrado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el propio usuario ni Admin.</response>
        /// <response code="404">El usuario no existe.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserResponseDto>> GetById(Guid id, CancellationToken ct = default)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Crea un usuario. Solo Admin.</summary>
        /// <param name="dto">Datos del nuevo usuario.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="201">Usuario creado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="404">El rol indicado no existe.</response>
        /// <response code="409">El correo electrónico ya está registrado.</response>
        [HttpPost]
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserResponseDto>> Create(
            [FromBody] CreateUserDto dto,
            CancellationToken ct = default)
        {
            var result = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Actualiza un usuario propio o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador del usuario.</param>
        /// <param name="dto">Datos actualizados.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Usuario actualizado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el propio usuario ni Admin.</response>
        /// <response code="404">El usuario no existe.</response>
        /// <response code="409">El correo electrónico ya pertenece a otro usuario.</response>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserResponseDto>> Update(
            Guid id,
            [FromBody] UpdateUserDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateAsync(id, dto, ct));

        /// <summary>Cambia el rol de un usuario. Solo Admin.</summary>
        /// <param name="id">Identificador del usuario.</param>
        /// <param name="dto">Rol nuevo (Admin o User).</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="200">Rol actualizado.</response>
        /// <response code="400">Datos inválidos.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">El usuario no tiene el rol Admin.</response>
        /// <response code="404">El usuario o el rol no existe.</response>
        /// <response code="409">No se puede quitar el propio rol Admin o dejar al sistema sin administradores.</response>
        [HttpPatch("{id:guid}/role")]
        [Authorize(Policy = nameof(Domain.Enums.UserRole.Admin))]
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserResponseDto>> UpdateRole(
            Guid id,
            [FromBody] UpdateUserRoleDto dto,
            CancellationToken ct = default)
            => Ok(await _service.UpdateRoleAsync(id, dto, ct));

        /// <summary>Elimina lógicamente un usuario propio o cualquiera si el solicitante es Admin.</summary>
        /// <param name="id">Identificador del usuario.</param>
        /// <param name="ct">Token de cancelación.</param>
        /// <response code="204">Usuario eliminado.</response>
        /// <response code="401">El usuario no está autenticado.</response>
        /// <response code="403">No es el propio usuario ni Admin.</response>
        /// <response code="404">El usuario no existe.</response>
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
