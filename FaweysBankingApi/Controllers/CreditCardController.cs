using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.CreditCards;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Features.CreditCards.Commands.AssignCreditCard;
using FaweysBankingApp.Core.Application.Features.CreditCards.Commands.CancelCreditCard;
using FaweysBankingApp.Core.Application.Features.CreditCards.Commands.UpdateCreditCardLimit;
using FaweysBankingApp.Core.Application.Features.CreditCards.Queries.GetCreditCardDetail;
using FaweysBankingApp.Core.Application.Features.CreditCards.Queries.GetCreditCards;
using FaweysBankingApp.Core.Domain.Common.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApi.Controllers
{
    [ApiController]
    [Authorize(Roles = nameof(Roles.Administrador))]
    [Route("api/credit-card")]
    [Produces("application/json")]
    public class CreditCardController : ControllerBase
    {
        private readonly IMediator _mediator;

        public CreditCardController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<CreditCardResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedResult<CreditCardResponseDto>>> Get(
            [FromQuery] int page = PaginationDefaults.DefaultPage,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
            [FromQuery] string? status = null,
            [FromQuery] string? identification = null,
            CancellationToken cancellationToken = default)
            => Ok(await _mediator.Send(
                new GetCreditCardsQuery(page, pageSize, status, identification),
                cancellationToken));

        [HttpPost]
        [ProducesResponseType(typeof(CreditCardResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CreditCardResponseDto>> Create(
            [FromBody] AssignCreditCardCommand? command,
            CancellationToken cancellationToken = default)
        {
            CreditCardResponseDto created = await _mediator.Send(
                command ?? new AssignCreditCardCommand(null, null),
                cancellationToken);

            return Created($"/api/credit-card/{created.Id}", created);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(CreditCardDetailResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CreditCardDetailResponseDto>> GetById(
            [FromRoute] int id,
            CancellationToken cancellationToken = default)
            => Ok(await _mediator.Send(
                new GetCreditCardDetailQuery(id),
                cancellationToken));

        [HttpPatch("{id:int}/limit")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateLimit(
            [FromRoute] int id,
            [FromBody] UpdateCreditLimitDto? body,
            CancellationToken cancellationToken = default)
        {
            await _mediator.Send(
                new UpdateCreditCardLimitCommand(id, body?.CreditLimit),
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:int}/cancel")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Cancel(
            [FromRoute] int id,
            CancellationToken cancellationToken = default)
        {
            await _mediator.Send(
                new CancelCreditCardCommand(id),
                cancellationToken);

            return NoContent();
        }
    }
}
