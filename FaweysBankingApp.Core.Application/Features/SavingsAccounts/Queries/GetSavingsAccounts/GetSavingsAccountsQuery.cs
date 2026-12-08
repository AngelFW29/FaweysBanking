using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.SavingsAccounts;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Application.Features.Common;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.SavingsAccounts.Queries.GetSavingsAccounts
{
    public record GetSavingsAccountsQuery(
        int Page,
        int PageSize,
        string? Identification,
        string? Status,
        string? Type) : IRequest<PagedResult<SavingsAccountListItemDto>>;

    public class GetSavingsAccountsQueryValidator
        : AbstractValidator<GetSavingsAccountsQuery>
    {
        public GetSavingsAccountsQueryValidator()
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

            RuleFor(query => query.Type)
                .Must(BeValidType)
                .WithMessage(
                    "El parámetro type solo puede tener los valores principal, secundaria o todas.");
        }

        private static bool BeValidStatus(string? status) =>
            string.IsNullOrWhiteSpace(status) ||
            status.Trim().ToLowerInvariant() is "activa" or "cancelada" or "todas";

        private static bool BeValidType(string? type) =>
            string.IsNullOrWhiteSpace(type) ||
            type.Trim().ToLowerInvariant() is "principal" or "secundaria" or "todas";
    }

    public class GetSavingsAccountsQueryHandler
        : IRequestHandler<GetSavingsAccountsQuery, PagedResult<SavingsAccountListItemDto>>
    {
        private readonly ISavingsService _savingsService;
        private readonly ISavingsAccountRepository _savingsAccounts;
        private readonly IUserQueryService _userQueryService;

        public GetSavingsAccountsQueryHandler(
            ISavingsService savingsService,
            ISavingsAccountRepository savingsAccounts,
            IUserQueryService userQueryService)
        {
            _savingsService = savingsService;
            _savingsAccounts = savingsAccounts;
            _userQueryService = userQueryService;
        }

        public async Task<PagedResult<SavingsAccountListItemDto>> Handle(
            GetSavingsAccountsQuery query,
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

                bool hasAccounts = await _savingsAccounts.ClientHasAccountsAsync(
                    client.ClientId,
                    cancellationToken);

                if (!hasAccounts)
                {
                    return EmptyPage(query.Page, query.PageSize);
                }
            }

            PagedResult<SavingsAccountDto> result = await _savingsService.GetPagedAsync(
                new SavingsAccountFilterDto
                {
                    Page = query.Page,
                    PageSize = query.PageSize,
                    IdCard = identification,
                    StatusFilter = ParseStatus(query.Status),
                    AccountType = ParseType(query.Type)
                },
                cancellationToken);

            IReadOnlyList<ClientSummaryDto> clients =
                await _userQueryService.GetClientsByIdsAsync(
                    result.Data.Select(item => item.ClientId),
                    cancellationToken);

            Dictionary<string, string> identifications = clients
                .ToDictionary(
                    client => client.ClientId,
                    client => client.IdCard,
                    StringComparer.Ordinal);

            return new PagedResult<SavingsAccountListItemDto>
            {
                Page = result.Page,
                PageSize = result.PageSize,
                TotalRecords = result.TotalRecords,
                Data = result.Data
                    .Select(item => ApiResponseMapper.ToListItem(
                        item,
                        identifications.GetValueOrDefault(item.ClientId, string.Empty)))
                    .ToList()
            };
        }

        private static PagedResult<SavingsAccountListItemDto> EmptyPage(
            int page,
            int pageSize) =>
            new()
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = 0,
                Data = []
            };

        private static SavingsAccountStatusFilter? ParseStatus(string? status) =>
            status?.Trim().ToLowerInvariant() switch
            {
                "activa" => SavingsAccountStatusFilter.Active,
                "cancelada" => SavingsAccountStatusFilter.Cancelled,
                "todas" => SavingsAccountStatusFilter.All,
                _ => null
            };

        private static AccountType? ParseType(string? type) =>
            type?.Trim().ToLowerInvariant() switch
            {
                "principal" => AccountType.Primary,
                "secundaria" => AccountType.Secondary,
                _ => null
            };
    }
}
