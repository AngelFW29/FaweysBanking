using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Features.Users.Commands;
using FaweysBankingApp.Core.Application.Features.Users.Queries;
using FaweysBankingApp.Core.Domain.Common.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FaweysBankingApi.Controllers
{
    /// <summary> Administración de usuarios. Solo disponible para el rol Administrador.</summary>
    [ApiController]
    [Route("api/users")]
    [Authorize(Roles = nameof(Roles.Administrador))]
    [Produces("application/json")]
    public class UsersController : ControllerBase
    {
        private readonly IMediator _mediator;
        public UsersController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary> Obtiene un listado paginado de usuarios, excluyendo a los de rol Comercio.</summary>
        /// <remarks>Ordenado del usuario más reciente al más antiguo.</remarks>
        /// <response code="200">Listado paginado.</response>
        /// <response code="400">Algún parámetro de consulta es inválido.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<UserDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedResult<UserDto>>> GetUsers([FromQuery] GetUsersQuery query) =>
            Ok(await _mediator.Send(query));

        /// <summary> Obtiene el detalle de un usuario, con su cuenta de ahorro principal.</summary>
        /// <param name="id">Identificador del usuario que se desea consultar.</param>
        /// <response code="200">Detalle del usuario.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        /// <response code="404">El usuario indicado no existe.</response>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserDetailDto>> GetUserById(string id) =>
            Ok(await _mediator.Send(new GetUserByIdQuery(id)));

        /// <summary> Obtiene un listado paginado de los usuarios con rol Comercio.</summary>
        /// <remarks>Ordenado del usuario más reciente al más antiguo. Cada usuario incluye su comercio asociado.</remarks>
        /// <response code="200">Listado paginado de usuarios de comercio.</response>
        /// <response code="400">Algún parámetro de consulta es inválido.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        [HttpGet("commerce")]
        [ProducesResponseType(typeof(PagedResult<CommerceUserDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedResult<CommerceUserDto>>> GetCommerceUsers([FromQuery] GetCommerceUsersQuery query) =>
            Ok(await _mediator.Send(query));

        /// <summary> Crea un usuario con rol Administrador, Cajero o Cliente.</summary>
        /// <remarks>
        /// El usuario queda inactivo y recibe por correo un token de activación (no un enlace).
        /// Si el rol es Cliente, se crea automáticamente su cuenta de ahorro principal.
        /// No se puede crear un usuario Comercio desde este endpoint.
        /// </remarks>
        /// <response code="201">Usuario creado.</response>
        /// <response code="400">Datos faltantes o inválidos.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        /// <response code="409">El nombre de usuario, el correo o la cédula ya están registrados.</response>
        [HttpPost]
        [ProducesResponseType(typeof(UserCreatedDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserCreatedDto>> CreateUser([FromBody] CreateUserCommand? command)
        {
            var created = await _mediator.Send(command ?? new CreateUserCommand());
            return CreatedAtAction(nameof(GetUserById), new { id = created.Id }, created);
        }

        /// <summary> Crea un usuario con rol Comercio y lo asocia a un comercio existente.</summary>
        /// <remarks>
        /// Cada comercio solo puede tener un usuario asociado. El usuario queda inactivo, recibe un token
        /// de activación por correo y se le crea una cuenta de ahorro principal con el balance inicial indicado.
        /// </remarks>
        /// <param name="commerceId">Identificador del comercio al que se asociará el usuario.</param>
        /// <param name="command">Datos necesarios para crear el usuario de comercio.</param>
        /// <response code="201">Usuario de comercio creado.</response>
        /// <response code="400">Datos faltantes o inválidos.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        /// <response code="404">El comercio indicado no existe.</response>
        /// <response code="409">El comercio ya tiene un usuario asociado, o el usuario, correo o cédula ya existen.</response>
        [HttpPost("commerce/{commerceId:int}")]
        [ProducesResponseType(typeof(CommerceUserCreatedDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CommerceUserCreatedDto>> CreateCommerceUser(int commerceId, [FromBody] CreateCommerceUserCommand? command)
        {
            command ??= new CreateCommerceUserCommand();
            command.CommerceId = commerceId;

            var created = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetUserById), new { id = created.Id }, created);
        }

        /// <summary> Modifica los datos de un usuario existente.</summary>
        /// <remarks>
        /// No se puede cambiar el rol. Si no se envía password, la contraseña actual no se modifica.
        /// Para usuarios Cliente o Comercio, un additionalAmount mayor que cero se suma a la cuenta principal
        /// y se registra como una transacción de Crédito.
        /// </remarks>
        /// <param name="id">Identificador del usuario que se desea actualizar.</param>
        /// <param name="command">Datos que se utilizarán para actualizar el usuario.</param>
        /// <response code="204">Usuario actualizado.</response>
        /// <response code="400">Datos faltantes o inválidos.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        /// <response code="404">El usuario indicado no existe.</response>
        /// <response code="409">El correo, el nombre de usuario o la cédula pertenecen a otro usuario.</response>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdateUser(string id, [FromBody] UpdateUserCommand? command)
        {
            command ??= new UpdateUserCommand();
            command.Id = id;

            await _mediator.Send(command);
            return NoContent();
        }

        /// <summary> Activa o inactiva un usuario.</summary>
        /// <remarks>
        /// Inactivar un usuario le impide iniciar sesión, pero no elimina sus productos financieros ni su historial.
        /// Un administrador no puede cambiar su propio estado.
        /// </remarks>
        /// <param name="id">Identificador del usuario al que se le cambiará el estado.</param>
        /// <param name="command">Datos que indican el nuevo estado del usuario.</param>
        /// <response code="204">Estado actualizado.</response>
        /// <response code="400">Cuerpo inválido o campo status faltante.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador, o intentó cambiar su propio estado.</response>
        /// <response code="404">El usuario indicado no existe.</response>
        [HttpPatch("{id}/status")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ChangeUserStatus(string id, [FromBody] ChangeUserStatusCommand? command)
        {
            command ??= new ChangeUserStatusCommand();
            command.Id = id;

            await _mediator.Send(command);
            return NoContent();
        }
    }
}