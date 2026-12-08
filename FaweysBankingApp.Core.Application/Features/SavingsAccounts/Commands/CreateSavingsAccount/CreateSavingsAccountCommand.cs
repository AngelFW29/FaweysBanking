using FaweysBankingApp.Core.Application.Dtos.Api.SavingsAccounts;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.Common;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.SavingsAccounts.Commands.CreateSavingsAccount
{
    public record CreateSavingsAccountCommand(
        string? ClientId,
        decimal? InitialBalance) : IRequest<SavingsAccountResponseDto>;

    public class CreateSavingsAccountCommandValidator
        : AbstractValidator<CreateSavingsAccountCommand>
    {
        public CreateSavingsAccountCommandValidator()
        {
            RuleFor(command => command.ClientId)
                .NotEmpty()
                .WithMessage("El campo clientId es obligatorio.");

            RuleFor(command => command.InitialBalance)
                .NotNull()
                .WithMessage("El campo initialBalance es obligatorio.")
                .GreaterThanOrEqualTo(0)
                .WithMessage("El balance inicial no puede ser negativo.");
        }
    }

    public class CreateSavingsAccountCommandHandler
        : IRequestHandler<CreateSavingsAccountCommand, SavingsAccountResponseDto>
    {
        private readonly ISavingsService _savingsService;
        private readonly IUserQueryService _userQueryService;

        public CreateSavingsAccountCommandHandler(
            ISavingsService savingsService,
            IUserQueryService userQueryService)
        {
            _savingsService = savingsService;
            _userQueryService = userQueryService;
        }

        public async Task<SavingsAccountResponseDto> Handle(
            CreateSavingsAccountCommand command,
            CancellationToken cancellationToken)
        {
            string clientId = command.ClientId!.Trim();

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                clientId,
                cancellationToken);

            if (client is null)
            {
                throw new NotFoundException("El cliente seleccionado no existe.");
            }

            try
            {
                SavingsAccountDto account = await _savingsService.CreateSecondaryAccountAsync(
                    new SaveSavingsAccountDto
                    {
                        ClientId = clientId,
                        InitialBalance = command.InitialBalance!.Value
                    },
                    cancellationToken);

                return ApiResponseMapper.ToResponse(account);
            }
            catch (InvalidOperationException exception)
                when (exception.Message.StartsWith(
                    "No fue posible generar",
                    StringComparison.Ordinal))
            {
                throw new ConflictException(
                    "No fue posible generar un número de cuenta único. Intente nuevamente.");
            }
        }
    }
}
