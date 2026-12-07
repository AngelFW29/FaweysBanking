using FaweysBankingApp.Core.Application.Common.Messages;
using FaweysBankingApp.Core.Application.Dtos.Api.Loans;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.Common;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Loans.Commands.CreateLoan
{
    public record CreateLoanCommand(
        string? ClientId,
        decimal? CapitalAmount,
        int? TermInMonths,
        decimal? AnnualInterestRate,
        bool ConfirmHighRisk = false) : IRequest<LoanResponseDto>;

    public class CreateLoanCommandValidator : AbstractValidator<CreateLoanCommand>
    {
        private static readonly HashSet<int> AllowedTerms =
        [
            6, 12, 18, 24, 30, 36, 42, 48, 54, 60
        ];

        public CreateLoanCommandValidator()
        {
            RuleFor(command => command.ClientId)
                .NotEmpty()
                .WithMessage("El campo clientId es obligatorio.");

            RuleFor(command => command.CapitalAmount)
                .NotNull()
                .WithMessage("El campo capitalAmount es obligatorio.")
                .GreaterThan(0)
                .WithMessage("El monto del préstamo debe ser mayor que cero.");

            RuleFor(command => command.TermInMonths)
                .NotNull()
                .WithMessage("El campo termInMonths es obligatorio.")
                .Must(term => term.HasValue && AllowedTerms.Contains(term.Value))
                .WithMessage(
                    "El plazo debe ser uno de los valores permitidos: 6, 12, 18, 24, 30, 36, 42, 48, 54 o 60 meses.");

            RuleFor(command => command.AnnualInterestRate)
                .NotNull()
                .WithMessage("El campo annualInterestRate es obligatorio.")
                .GreaterThanOrEqualTo(0)
                .WithMessage("La tasa de interés anual no puede ser negativa.");
        }
    }

    public class CreateLoanCommandHandler
        : IRequestHandler<CreateLoanCommand, LoanResponseDto>
    {
        private readonly ILoanService _loanService;
        private readonly IUserQueryService _userQueryService;

        public CreateLoanCommandHandler(
            ILoanService loanService,
            IUserQueryService userQueryService)
        {
            _loanService = loanService;
            _userQueryService = userQueryService;
        }

        public async Task<LoanResponseDto> Handle(
            CreateLoanCommand command,
            CancellationToken cancellationToken)
        {
            string clientId = command.ClientId!.Trim();

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                clientId,
                cancellationToken);

            if (client is null)
            {
                throw new NotFoundException(LoanMessages.ClientNotFound);
            }

            var dto = new SaveLoanDto
            {
                ClientId = clientId,
                Amount = command.CapitalAmount,
                TermInMonths = command.TermInMonths,
                AnnualInterestRate = command.AnnualInterestRate
            };

            if (!command.ConfirmHighRisk)
            {
                LoanRiskAssessmentDto risk = await _loanService.EvaluateRiskAsync(
                    dto,
                    cancellationToken);

                if (risk.RequiresConfirmation)
                {
                    string riskType = risk.CurrentDebt > risk.AverageDebt
                        ? "CurrentHighRisk"
                        : "ProjectedHighRisk";

                    throw new HighRiskConflictException(
                        risk.WarningMessage ?? LoanMessages.HighRiskProjected,
                        riskType,
                        risk.CurrentDebt,
                        risk.ProjectedDebt,
                        risk.AverageDebt);
                }
            }

            LoanOperationResultDto result = await _loanService.CreateAsync(
                dto,
                command.ConfirmHighRisk,
                cancellationToken);

            if (result.Loan is null)
            {
                throw new ConflictException("No fue posible crear el préstamo.");
            }

            return ApiResponseMapper.ToResponse(result.Loan);
        }
    }
}
