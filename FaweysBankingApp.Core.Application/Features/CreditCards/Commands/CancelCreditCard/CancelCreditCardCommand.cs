using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.CreditCards.Commands.CancelCreditCard
{
    public record CancelCreditCardCommand(int Id) : IRequest;

    public class CancelCreditCardCommandValidator
        : AbstractValidator<CancelCreditCardCommand>
    {
        public CancelCreditCardCommandValidator()
        {
            RuleFor(command => command.Id)
                .GreaterThan(0)
                .WithMessage("El identificador de la tarjeta debe ser mayor que cero.");
        }
    }

    public class CancelCreditCardCommandHandler
        : IRequestHandler<CancelCreditCardCommand>
    {
        private readonly ICardService _cardService;
        private readonly ICreditCardRepository _creditCards;

        public CancelCreditCardCommandHandler(
            ICardService cardService,
            ICreditCardRepository creditCards)
        {
            _cardService = cardService;
            _creditCards = creditCards;
        }

        public async Task Handle(
            CancelCreditCardCommand command,
            CancellationToken cancellationToken)
        {
            bool exists = await _creditCards.ExistsAsync(
                card => card.Id == command.Id,
                cancellationToken);

            if (!exists)
            {
                throw new NotFoundException("La tarjeta seleccionada no existe.");
            }

            await _cardService.CancelCardAsync(command.Id, cancellationToken);
        }
    }
}
