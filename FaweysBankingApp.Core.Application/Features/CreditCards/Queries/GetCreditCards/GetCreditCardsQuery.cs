using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.CreditCards;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Features.Common;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.CreditCards.Queries.GetCreditCards
{
    public record GetCreditCardsQuery(
        int Page,
        int PageSize,
        string? Status,
        string? Identification) : IRequest<PagedResult<CreditCardResponseDto>>;

    public class GetCreditCardsQueryValidator
        : AbstractValidator<GetCreditCardsQuery>
    {
        public GetCreditCardsQueryValidator()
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
                    "El parámetro status solo puede tener los valores activa, cancelada o todas.");
        }

        private static bool BeValidStatus(string? status) =>
            string.IsNullOrWhiteSpace(status) ||
            status.Trim().ToLowerInvariant() is "activa" or "cancelada" or "todas";
    }

    public class GetCreditCardsQueryHandler
        : IRequestHandler<GetCreditCardsQuery, PagedResult<CreditCardResponseDto>>
    {
        private readonly ICardService _cardService;
        private readonly ICreditCardRepository _creditCards;
        private readonly IUserQueryService _userQueryService;

        public GetCreditCardsQueryHandler(
            ICardService cardService,
            ICreditCardRepository creditCards,
            IUserQueryService userQueryService)
        {
            _cardService = cardService;
            _creditCards = creditCards;
            _userQueryService = userQueryService;
        }

        public async Task<PagedResult<CreditCardResponseDto>> Handle(
            GetCreditCardsQuery query,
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

                bool hasCards = await _creditCards.ClientHasCardsAsync(
                    client.ClientId,
                    cancellationToken);

                if (!hasCards)
                {
                    return EmptyPage(query.Page, query.PageSize);
                }
            }

            PagedResult<CreditCardDto> result = await _cardService.GetPagedAsync(
                new CardFilterDto
                {
                    Page = query.Page,
                    PageSize = query.PageSize,
                    IdCard = identification,
                    StatusFilter = ParseStatus(query.Status)
                },
                cancellationToken);

            return new PagedResult<CreditCardResponseDto>
            {
                Page = result.Page,
                PageSize = result.PageSize,
                TotalRecords = result.TotalRecords,
                Data = result.Data
                    .Select(ApiResponseMapper.ToResponse)
                    .ToList()
            };
        }

        private static PagedResult<CreditCardResponseDto> EmptyPage(
            int page,
            int pageSize) =>
            new()
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = 0,
                Data = []
            };

        private static CardStatusFilter? ParseStatus(string? status) =>
            status?.Trim().ToLowerInvariant() switch
            {
                "activa" => CardStatusFilter.Active,
                "cancelada" => CardStatusFilter.Cancelled,
                "todas" => CardStatusFilter.All,
                _ => null
            };
    }
}
