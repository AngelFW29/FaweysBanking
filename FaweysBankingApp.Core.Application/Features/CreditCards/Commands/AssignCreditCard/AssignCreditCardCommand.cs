using FaweysBankingApp.Core.Application.Dtos.Api.CreditCards;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.Common;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.CreditCards.Commands.AssignCreditCard
{
    public record AssignCreditCardCommand(
        string? ClientId,
        decimal? CreditLimit) : IRequest<CreditCardResponseDto>;

    public class AssignCreditCardCommandValidator
        : AbstractValidator<AssignCreditCardCommand>
    {
        public AssignCreditCardCommandValidator()
        {
            RuleFor(command => command.ClientId)
                .NotEmpty()
                .WithMessage("El campo clientId es obligatorio.");

            RuleFor(command => command.CreditLimit)
                .NotNull()
                .WithMessage("El campo creditLimit es obligatorio.")
                .GreaterThan(0)
                .WithMessage("El límite de crédito debe ser mayor que cero.");
        }
    }

    public class AssignCreditCardCommandHandler
        : IRequestHandler<AssignCreditCardCommand, CreditCardResponseDto>
    {
        private readonly ICardService _cardService;
        private readonly IUserQueryService _userQueryService;

        public AssignCreditCardCommandHandler(
            ICardService cardService,
            IUserQueryService userQueryService)
        {
            _cardService = cardService;
            _userQueryService = userQueryService;
        }

        public async Task<CreditCardResponseDto> Handle(
            AssignCreditCardCommand command,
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
                CardOperationResultDto result = await _cardService.AssignCardAsync(
                    new SaveCreditCardDto
                    {
                        ClientId = clientId,
                        CreditLimit = command.CreditLimit!.Value
                    },
                    cancellationToken);

                return ApiResponseMapper.ToResponse(result.Card);
            }
            catch (InvalidOperationException exception)
                when (exception.Message.StartsWith(
                    "No fue posible generar",
                    StringComparison.Ordinal))
            {
                throw new ConflictException(
                    "No fue posible generar un número de tarjeta único. Intente nuevamente.");
            }
        }
    }
}
