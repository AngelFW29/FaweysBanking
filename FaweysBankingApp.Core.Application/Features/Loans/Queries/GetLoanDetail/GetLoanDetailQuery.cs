using FaweysBankingApp.Core.Application.Dtos.Api.Loans;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.Common;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Loans.Queries.GetLoanDetail
{
    public record GetLoanDetailQuery(int Id) : IRequest<LoanDetailResponseDto>;

    public class GetLoanDetailQueryValidator : AbstractValidator<GetLoanDetailQuery>
    {
        public GetLoanDetailQueryValidator()
        {
            RuleFor(query => query.Id)
                .GreaterThan(0)
                .WithMessage("El identificador del préstamo debe ser mayor que cero.");
        }
    }

    public class GetLoanDetailQueryHandler
        : IRequestHandler<GetLoanDetailQuery, LoanDetailResponseDto>
    {
        private readonly ILoanService _loanService;
        private readonly ILoanRepository _loans;

        public GetLoanDetailQueryHandler(
            ILoanService loanService,
            ILoanRepository loans)
        {
            _loanService = loanService;
            _loans = loans;
        }

        public async Task<LoanDetailResponseDto> Handle(
            GetLoanDetailQuery query,
            CancellationToken cancellationToken)
        {
            bool exists = await _loans.ExistsAsync(
                loan => loan.Id == query.Id,
                cancellationToken);

            if (!exists)
            {
                throw new NotFoundException("El préstamo seleccionado no existe.");
            }

            LoanDetailDto detail = await _loanService.GetDetailAsync(
                query.Id,
                cancellationToken);

            return ApiResponseMapper.ToDetail(detail);
        }
    }
}
