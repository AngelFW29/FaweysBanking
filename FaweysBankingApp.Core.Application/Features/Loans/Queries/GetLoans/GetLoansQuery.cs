using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.Loans;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.Features.Common;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Loans.Queries.GetLoans
{
    public record GetLoansQuery(
        int Page,
        int PageSize,
        string? Status,
        string? Identification) : IRequest<PagedResult<LoanResponseDto>>;

    public class GetLoansQueryValidator : AbstractValidator<GetLoansQuery>
    {
        public GetLoansQueryValidator()
        {
            RuleFor(query => query.Page)
                .GreaterThan(0)
                .WithMessage("El parámetro page debe ser mayor que cero.");

            RuleFor(query => query.PageSize)
                .InclusiveBetween(1, PaginationDefaults.MaxPageSize)
                .WithMessage(
                    $"El parámetro pageSize debe estar entre 1 y {PaginationDefaults.MaxPageSize}.");

            RuleFor(query => query.Status)
                .Must(BeValidStatus)
                .WithMessage(
                    "El parámetro status solo puede tener los valores activos, completados o todos.");
        }

        private static bool BeValidStatus(string? status) =>
            string.IsNullOrWhiteSpace(status) ||
            status.Trim().ToLowerInvariant() is "activos" or "completados" or "todos";
    }

    public class GetLoansQueryHandler
        : IRequestHandler<GetLoansQuery, PagedResult<LoanResponseDto>>
    {
        private readonly ILoanService _loanService;
        private readonly ILoanRepository _loans;
        private readonly IUserQueryService _userQueryService;

        public GetLoansQueryHandler(
            ILoanService loanService,
            ILoanRepository loans,
            IUserQueryService userQueryService)
        {
            _loanService = loanService;
            _loans = loans;
            _userQueryService = userQueryService;
        }

        public async Task<PagedResult<LoanResponseDto>> Handle(
            GetLoansQuery query,
            CancellationToken cancellationToken)
        {
            string? identification = string.IsNullOrWhiteSpace(query.Identification)
                ? null
                : query.Identification.Trim();

            if (identification is not null)
            {
                ClientSummaryDto? client = await _userQueryService.GetClientByIdCardAsync(
                    identification,
                    cancellationToken);

                if (client is null)
                {
                    return EmptyPage(query.Page, query.PageSize);
                }

                bool hasLoans = await _loans.ExistsAsync(
                    loan => loan.ClientId == client.ClientId,
                    cancellationToken);

                if (!hasLoans)
                {
                    return EmptyPage(query.Page, query.PageSize);
                }
            }

            PagedResult<LoanDto> result = await _loanService.GetPagedAsync(
                new LoanFilterDto
                {
                    Page = query.Page,
                    PageSize = query.PageSize,
                    IdCard = identification,
                    StatusFilter = ParseStatus(query.Status)
                },
                cancellationToken);

            return new PagedResult<LoanResponseDto>
            {
                Page = result.Page,
                PageSize = result.PageSize,
                TotalRecords = result.TotalRecords,
                Data = result.Data
                    .Select(ApiResponseMapper.ToResponse)
                    .ToList()
            };
        }

        private static PagedResult<LoanResponseDto> EmptyPage(
            int page,
            int pageSize) =>
            new()
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = 0,
                Data = []
            };

        private static LoanStatusFilter? ParseStatus(string? status) =>
            status?.Trim().ToLowerInvariant() switch
            {
                "activos" => LoanStatusFilter.Active,
                "completados" => LoanStatusFilter.Completed,
                "todos" => LoanStatusFilter.All,
                _ => null
            };
    }
}
