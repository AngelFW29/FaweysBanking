using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.SavingsAccounts;
using FaweysBankingApp.Core.Application.Features.SavingsAccounts.Commands.CancelSavingsAccount;
using FaweysBankingApp.Core.Application.Features.SavingsAccounts.Commands.CreateSavingsAccount;
using FaweysBankingApp.Core.Application.Features.SavingsAccounts.Queries.GetSavingsAccountTransactions;
using FaweysBankingApp.Core.Application.Features.SavingsAccounts.Queries.GetSavingsAccounts;
using FaweysBankingApp.Core.Domain.Common.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApi.Controllers
{

    [ApiController]
    [Authorize(Roles = nameof(Roles.Administrador))]
    [Route("api/savings-account")]
    [Produces("application/json")]
    public class SavingsAccountController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SavingsAccountController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<SavingsAccountListItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedResult<SavingsAccountListItemDto>>> Get(
            [FromQuery] int page = PaginationDefaults.DefaultPage,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
            [FromQuery] string? identification = null,
            [FromQuery] string? status = null,
            [FromQuery] string? type = null,
            CancellationToken cancellationToken = default)
            => Ok(await _mediator.Send(
                new GetSavingsAccountsQuery(page, pageSize, identification, status, type),
                cancellationToken));

        [HttpPost]
        [ProducesResponseType(typeof(SavingsAccountResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<SavingsAccountResponseDto>> Create(
            [FromBody] CreateSavingsAccountCommand? command,
            CancellationToken cancellationToken = default)
        {
            SavingsAccountResponseDto created = await _mediator.Send(
                command ?? new CreateSavingsAccountCommand(null, null),
                cancellationToken);

            return Created(
                $"/api/savings-account/{created.AccountNumber}/transactions",
                created);
        }

        [HttpGet("{accountNumber}/transactions")]
        [ProducesResponseType(typeof(SavingsAccountTransactionsResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SavingsAccountTransactionsResponseDto>> GetTransactions(
            [FromRoute] string accountNumber,
            [FromQuery] int page = PaginationDefaults.DefaultPage,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
            CancellationToken cancellationToken = default)
            => Ok(await _mediator.Send(
                new GetSavingsAccountTransactionsQuery(accountNumber, page, pageSize),
                cancellationToken));

        [HttpPatch("{accountNumber}/cancel")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Cancel(
            [FromRoute] string accountNumber,
            CancellationToken cancellationToken = default)
        {
            await _mediator.Send(
                new CancelSavingsAccountCommand(accountNumber),
                cancellationToken);

            return NoContent();
        }
    }
}
