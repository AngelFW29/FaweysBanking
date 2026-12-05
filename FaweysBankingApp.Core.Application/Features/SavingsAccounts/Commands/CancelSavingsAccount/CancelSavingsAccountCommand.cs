using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.SavingsAccounts.Commands.CancelSavingsAccount
{
    public record CancelSavingsAccountCommand(string AccountNumber) : IRequest;

    public class CancelSavingsAccountCommandValidator
        : AbstractValidator<CancelSavingsAccountCommand>
    {
        public CancelSavingsAccountCommandValidator()
        {
            RuleFor(command => command.AccountNumber)
                .NotEmpty()
                .WithMessage("El número de cuenta es obligatorio.");
        }
    }

    public class CancelSavingsAccountCommandHandler
        : IRequestHandler<CancelSavingsAccountCommand>
    {
        private readonly ISavingsService _savingsService;
        private readonly ISavingsAccountRepository _savingsAccounts;

        public CancelSavingsAccountCommandHandler(
            ISavingsService savingsService,
            ISavingsAccountRepository savingsAccounts)
        {
            _savingsService = savingsService;
            _savingsAccounts = savingsAccounts;
        }

        public async Task Handle(
            CancelSavingsAccountCommand command,
            CancellationToken cancellationToken)
        {
            string accountNumber = command.AccountNumber.Trim();

            SavingsAccount? account = await _savingsAccounts.GetByAccountNumberAsync(
                accountNumber,
                cancellationToken);

            if (account is null)
            {
                throw new NotFoundException("La cuenta seleccionada no existe.");
            }

            await _savingsService.CancelAsync(accountNumber, cancellationToken);
        }
    }
}
