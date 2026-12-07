using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.Loans;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.Features.Loans.Commands.CreateLoan;
using FaweysBankingApp.Core.Application.Features.Loans.Commands.UpdateLoanRate;
using FaweysBankingApp.Core.Application.Features.Loans.Queries.GetLoanDetail;
using FaweysBankingApp.Core.Application.Features.Loans.Queries.GetLoans;
using FaweysBankingApp.Core.Domain.Common.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApi.Controllers
{
    [ApiController]
    [Authorize(Roles = nameof(Roles.Administrador))]
    [Route("api/loan")]
    [Produces("application/json")]
    public class LoanController : ControllerBase
    {
        private readonly IMediator _mediator;

        public LoanController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<LoanResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedResult<LoanResponseDto>>> Get(
            [FromQuery] int page = PaginationDefaults.DefaultPage,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
            [FromQuery] string? status = null,
            [FromQuery] string? identification = null,
            CancellationToken cancellationToken = default)
            => Ok(await _mediator.Send(
                new GetLoansQuery(page, pageSize, status, identification),
                cancellationToken));

        [HttpPost]
        [ProducesResponseType(typeof(LoanResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<LoanResponseDto>> Create(
            [FromBody] CreateLoanCommand? command,
            CancellationToken cancellationToken = default)
        {
            LoanResponseDto created = await _mediator.Send(
                command ?? new CreateLoanCommand(null, null, null, null),
                cancellationToken);

            return Created($"/api/loan/{created.Id}", created);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(LoanDetailResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<LoanDetailResponseDto>> GetById(
            [FromRoute] int id,
            CancellationToken cancellationToken = default)
            => Ok(await _mediator.Send(
                new GetLoanDetailQuery(id),
                cancellationToken));

        [HttpPatch("{id:int}/rate")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateRate(
            [FromRoute] int id,
            [FromBody] UpdateLoanRateDto? body,
            CancellationToken cancellationToken = default)
        {
            await _mediator.Send(
                new UpdateLoanRateCommand(id, body?.AnnualInterestRate),
                cancellationToken);

            return NoContent();
        }
    }
}
