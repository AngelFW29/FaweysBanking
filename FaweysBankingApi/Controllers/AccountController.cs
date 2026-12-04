using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Features.Account.Commands;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApi.Controllers
{
    [ApiController]
    [Route("account")]
    public class AccountController : ControllerBase
    {
        private readonly IMediator _mediator;
        public AccountController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("login")]
        public async Task<ActionResult<JwtResponseDto>> Login([FromBody] LoginCommand? command) =>
            Ok(await _mediator.Send(command ?? new LoginCommand(null, null)));

        [HttpPost("confirm")]
        public async Task<IActionResult> Confirm([FromBody] ConfirmAccountCommand? command)
        {
            await _mediator.Send(command ?? new ConfirmAccountCommand(null));
            return NoContent();
        }

        [HttpPost("get-reset-token")]
        public async Task<IActionResult> GetResetToken([FromBody] GetResetTokenCommand? command)
        {
            await _mediator.Send(command ?? new GetResetTokenCommand(null));
            return NoContent();
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordCommand? command)
        {
            await _mediator.Send(command ?? new ResetPasswordCommand(null, null, null, null));
            return NoContent();
        }
    }
}
