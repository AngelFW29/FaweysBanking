using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.SavingsAccounts;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.Common;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.SavingsAccounts.Queries.GetSavingsAccountTransactions
{
    public record GetSavingsAccountTransactionsQuery(
        string AccountNumber,
        int Page,
        int PageSize) : IRequest<SavingsAccountTransactionsResponseDto>;

    public class GetSavingsAccountTransactionsQueryValidator
        : AbstractValidator<GetSavingsAccountTransactionsQuery>
    {
        public GetSavingsAccountTransactionsQueryValidator()
        {
            RuleFor(query => query.AccountNumber)
                .NotEmpty()
                .WithMessage("El número de cuenta es obligatorio.");

            RuleFor(query => query.Page)
                .GreaterThan(0)
                .WithMessage("El parámetro page debe ser mayor que cero.");

            RuleFor(query => query.PageSize)
                .InclusiveBetween(1, PaginationDefaults.MaxPageSize)
                .WithMessage(
                    $"El parámetro pageSize debe estar entre 1 y {PaginationDefaults.MaxPageSize}.");
        }
    }

    public class GetSavingsAccountTransactionsQueryHandler
        : IRequestHandler<GetSavingsAccountTransactionsQuery, SavingsAccountTransactionsResponseDto>
    {
        private readonly ISavingsService _savingsService;
        private readonly ISavingsAccountRepository _savingsAccounts;

        public GetSavingsAccountTransactionsQueryHandler(
            ISavingsService savingsService,
            ISavingsAccountRepository savingsAccounts)
        {
            _savingsService = savingsService;
            _savingsAccounts = savingsAccounts;
        }

        public async Task<SavingsAccountTransactionsResponseDto> Handle(
            GetSavingsAccountTransactionsQuery query,
            CancellationToken cancellationToken)
        {
            string accountNumber = query.AccountNumber.Trim();

            bool exists = await _savingsAccounts.ExistsAsync(
                account => account.AccountNumber == accountNumber,
                cancellationToken);

            if (!exists)
            {
                throw new NotFoundException("La cuenta seleccionada no existe.");
            }

            SavingsAccountDetailDto detail = await _savingsService.GetDetailAsync(
                accountNumber,
                query.Page,
                query.PageSize,
                cancellationToken);

            return new SavingsAccountTransactionsResponseDto
            {
                AccountNumber = detail.AccountNumber,
                ClientFullName = detail.ClientFullName,
                Balance = detail.Balance,
                Type = EnumDisplay.For(detail.Type),
                Status = EnumDisplay.For(detail.Status),
                Transactions = new PagedResult<AccountTransactionResponseDto>
                {
                    Page = detail.Transactions.Page,
                    PageSize = detail.Transactions.PageSize,
                    TotalRecords = detail.Transactions.TotalRecords,
                    Data = detail.Transactions.Data
                        .Select(ApiResponseMapper.ToResponse)
                        .ToList()
                }
            };
        }
    }
}
