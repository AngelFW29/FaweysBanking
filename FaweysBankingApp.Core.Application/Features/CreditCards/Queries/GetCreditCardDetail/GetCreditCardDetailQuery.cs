using FaweysBankingApp.Core.Application.Dtos.Api.CreditCards;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.Common;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.CreditCards.Queries.GetCreditCardDetail
{
    public record GetCreditCardDetailQuery(int Id) : IRequest<CreditCardDetailResponseDto>;

    public class GetCreditCardDetailQueryValidator
        : AbstractValidator<GetCreditCardDetailQuery>
    {
        public GetCreditCardDetailQueryValidator()
        {
            RuleFor(query => query.Id)
                .GreaterThan(0)
                .WithMessage("El identificador de la tarjeta debe ser mayor que cero.");
        }
    }

    public class GetCreditCardDetailQueryHandler
        : IRequestHandler<GetCreditCardDetailQuery, CreditCardDetailResponseDto>
    {
        private readonly ICardService _cardService;
        private readonly ICreditCardRepository _creditCards;

        public GetCreditCardDetailQueryHandler(
            ICardService cardService,
            ICreditCardRepository creditCards)
        {
            _cardService = cardService;
            _creditCards = creditCards;
        }

        public async Task<CreditCardDetailResponseDto> Handle(
            GetCreditCardDetailQuery query,
            CancellationToken cancellationToken)
        {
            bool exists = await _creditCards.ExistsAsync(
                card => card.Id == query.Id,
                cancellationToken);

            if (!exists)
            {
                throw new NotFoundException("La tarjeta seleccionada no existe.");
            }

            CardDetailDto detail = await _cardService.GetFullDetailAsync(
                query.Id,
                cancellationToken);

            return ApiResponseMapper.ToDetail(detail);
        }
    }
}
