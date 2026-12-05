using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Commerce;
using FaweysBankingApp.Core.Application.Features.Commerces.Commands;
using FaweysBankingApp.Core.Application.Features.Commerces.Queries;
using FaweysBankingApp.Core.Domain.Common.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApi.Controllers
{
    /// <summary> Administración de comercios usados por Hermes Pay. Solo disponible para el rol Administrador.</summary>
    [ApiController]
    [Route("api/commerce")]
    [Authorize(Roles = nameof(Roles.Administrador))]
    [Produces("application/json")]
    public class CommerceController : ControllerBase
    {
        private readonly IMediator _mediator;
        public CommerceController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary> Obtiene un listado paginado de comercios.</summary>
        /// <remarks>Por defecto muestra solo los activos, del más reciente al más antiguo.</remarks>
        /// <response code="200">Listado paginado de comercios.</response>
        /// <response code="400">Algún parámetro de consulta es inválido.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<CommerceDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedResult<CommerceDto>>> GetCommerces([FromQuery] GetCommercesQuery query) =>
            Ok(await _mediator.Send(query));

        /// <summary> Obtiene el detalle de un comercio, con su usuario asociado.</summary>
        /// <param name="id">Identificador del comercio que se desea consultar.</param>
        /// <response code="200">Detalle del comercio.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        /// <response code="404">El comercio indicado no existe.</response>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(CommerceDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CommerceDetailDto>> GetCommerceById(int id) =>
            Ok(await _mediator.Send(new GetCommerceByIdQuery(id)));
        
        /// <summary> Crea un comercio.</summary>
        /// <remarks>
        /// Solo registra el comercio, que queda activo. El usuario de comercio se crea después con
        /// POST /api/users/commerce/{commerceId}.
        /// </remarks>
        /// <response code="201">Comercio creado.</response>
        /// <response code="400">Datos faltantes o inválidos.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        /// <response code="409">Ya existe un comercio con el mismo RNC o correo electrónico.</response>
        [HttpPost]
        [ProducesResponseType(typeof(CommerceDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CommerceDto>> CreateCommerce([FromBody] CreateCommerceCommand? command)
        {
            var created = await _mediator.Send(command ?? new CreateCommerceCommand());
            return CreatedAtAction(nameof(GetCommerceById), new { id = created.Id }, created);
        }

        /// <summary> Actualiza los datos de un comercio.</summary>
        /// <remarks>No modifica el estado del comercio: para eso se usa PATCH /api/commerce/{id}/status.</remarks>
        /// <param name="id">Identificador del comercio que se desea actualizar.</param>
        /// <param name="command">Datos que se utilizarán para actualizar el comercio.</param>
        /// <response code="204">Comercio actualizado.</response>
        /// <response code="400">Datos faltantes o inválidos.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        /// <response code="404">El comercio indicado no existe.</response>
        /// <response code="409">El RNC o el correo electrónico pertenecen a otro comercio.</response>
        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdateCommerce(int id, [FromBody] UpdateCommerceCommand? command)
        {
            command ??= new UpdateCommerceCommand();
            command.Id = id;

            await _mediator.Send(command);
            return NoContent();
        }

        /// <summary> Activa o desactiva un comercio.</summary>
        /// <remarks>
        /// Al desactivar un comercio, su usuario asociado queda inactivo. Al reactivarlo, el usuario
        /// no se activa: debe restablecer su contraseña. Un comercio inactivo no puede procesar pagos.
        /// </remarks>
        /// <param name="id">Identificador del comercio al que se le cambiará el estado.</param>
        /// <param name="command">Datos que indican el nuevo estado del comercio.</param>
        /// <response code="204">Estado actualizado.</response>
        /// <response code="400">Cuerpo inválido o campo status faltante.</response>
        /// <response code="401">Token ausente, inválido o expirado.</response>
        /// <response code="403">El usuario autenticado no es Administrador.</response>
        /// <response code="404">El comercio indicado no existe.</response>
        [HttpPatch("{id:int}/status")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ChangeCommerceStatus(int id, [FromBody] ChangeCommerceStatusCommand? command)
        {
            command ??= new ChangeCommerceStatusCommand();
            command.Id = id;

            await _mediator.Send(command);
            return NoContent();
        }
    }
}
