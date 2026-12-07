using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Loans.Commands.UpdateLoanRate
{
    public record UpdateLoanRateCommand(
        int Id,
        decimal? AnnualInterestRate) : IRequest;

    public class UpdateLoanRateCommandValidator
        : AbstractValidator<UpdateLoanRateCommand>
    {
        public UpdateLoanRateCommandValidator()
        {
            RuleFor(command => command.Id)
                .GreaterThan(0)
                .WithMessage("El identificador del préstamo debe ser mayor que cero.");

            RuleFor(command => command.AnnualInterestRate)
                .NotNull()
                .WithMessage("El campo annualInterestRate es obligatorio.")
                .GreaterThanOrEqualTo(0)
                .WithMessage("La tasa de interés anual no puede ser negativa.");
        }
    }

    public class UpdateLoanRateCommandHandler
        : IRequestHandler<UpdateLoanRateCommand>
    {
        private readonly ILoanService _loanService;
        private readonly ILoanRepository _loans;

        public UpdateLoanRateCommandHandler(
            ILoanService loanService,
            ILoanRepository loans)
        {
            _loanService = loanService;
            _loans = loans;
        }

        public async Task Handle(
            UpdateLoanRateCommand command,
            CancellationToken cancellationToken)
        {
            bool exists = await _loans.ExistsAsync(
                loan => loan.Id == command.Id,
                cancellationToken);

            if (!exists)
            {
                throw new NotFoundException("El préstamo seleccionado no existe.");
            }

            await _loanService.UpdateRateAsync(
                command.Id,
                new UpdateLoanRateDto
                {
                    AnnualInterestRate = command.AnnualInterestRate
                },
                cancellationToken);
        }
    }
}
