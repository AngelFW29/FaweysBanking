using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.CreditCards.Commands.UpdateCreditCardLimit
{
    public record UpdateCreditCardLimitCommand(
        int Id,
        decimal? CreditLimit) : IRequest;

    public class UpdateCreditCardLimitCommandValidator
        : AbstractValidator<UpdateCreditCardLimitCommand>
    {
        public UpdateCreditCardLimitCommandValidator()
        {
            RuleFor(command => command.Id)
                .GreaterThan(0)
                .WithMessage("El identificador de la tarjeta debe ser mayor que cero.");

            RuleFor(command => command.CreditLimit)
                .NotNull()
                .WithMessage("El campo creditLimit es obligatorio.")
                .GreaterThan(0)
                .WithMessage("El límite de crédito debe ser mayor que cero.");
        }
    }

    public class UpdateCreditCardLimitCommandHandler
        : IRequestHandler<UpdateCreditCardLimitCommand>
    {
        private readonly ICardService _cardService;
        private readonly ICreditCardRepository _creditCards;

        public UpdateCreditCardLimitCommandHandler(
            ICardService cardService,
            ICreditCardRepository creditCards)
        {
            _cardService = cardService;
            _creditCards = creditCards;
        }

        public async Task Handle(
            UpdateCreditCardLimitCommand command,
            CancellationToken cancellationToken)
        {
            bool exists = await _creditCards.ExistsAsync(
                card => card.Id == command.Id,
                cancellationToken);

            if (!exists)
            {
                throw new NotFoundException("La tarjeta seleccionada no existe.");
            }

            await _cardService.UpdateCreditLimitAsync(
                command.Id,
                new UpdateCreditLimitDto { CreditLimit = command.CreditLimit },
                cancellationToken);
        }
    }
}
