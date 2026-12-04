using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Features.Account.Commands;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApi.Controllers
{
    /// <summary>Autenticación y administración inicial de cuentas de la API.</summary>
    [ApiController]
    [Route("account")]
    [Produces("application/json")]
    public class AccountController : ControllerBase
    {
        private readonly IMediator _mediator;
        public AccountController(IMediator mediator)
        {
            _mediator = mediator;
        }
        /// <summary> Inicia sesión y devuelve un token JWT.</summary>
        /// <remarks>Disponible para usuarios con rol Administrador o Comercio. No requiere token.</remarks>
        /// <response code="200">Token generado.</response>
        /// <response code="400">Faltan parámetros requeridos.</response>
        /// <response code="401">Credenciales inválidas o cuenta inactiva.</response>
        /// <response code="403">El usuario no tiene un rol permitido para usar la API.</response>
        [HttpPost("login")]
        [ProducesResponseType(typeof(JwtResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<JwtResponseDto>> Login([FromBody] LoginCommand? command) =>
            Ok(await _mediator.Send(command ?? new LoginCommand(null, null)));


        /// <summary> Confirma y activa una cuenta con el token enviado por correo.</summary>
        /// <response code="204">Cuenta confirmada.</response>
        /// <response code="400">Token vacío, inválido, utilizado o no asociado a un usuario válido.</response>
        [HttpPost("confirm")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Confirm([FromBody] ConfirmAccountCommand? command)
        {
            await _mediator.Send(command ?? new ConfirmAccountCommand(null));
            return NoContent();
        }

        /// <summary> Solicita un token para restablecer la contraseña.</summary>
        /// <remarks>
        /// La cuenta queda inactiva temporalmente y el token se envía en el cuerpo del correo, con vigencia de 30 minutos.
        /// </remarks>
        /// <response code="204">Token generado y enviado al correo del usuario.</response>
        /// <response code="400">El usuario no existe, no tiene correo o no tiene un rol permitido.</response>
        [HttpPost("get-reset-token")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetResetToken([FromBody] GetResetTokenCommand? command)
        {
            await _mediator.Send(command ?? new GetResetTokenCommand(null));
            return NoContent();
        }

        /// <summary> Cambia la contraseña usando el token de restablecimiento.</summary>
        /// <response code="204">Contraseña actualizada; el usuario queda activo.</response>
        /// <response code="400">Campos faltantes, token inválido, vencido o utilizado, o contraseñas distintas.</response>
        [HttpPost("reset-password")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordCommand? command)
        {
            await _mediator.Send(command ?? new ResetPasswordCommand(null, null, null, null));
            return NoContent();
        }
    }
}
