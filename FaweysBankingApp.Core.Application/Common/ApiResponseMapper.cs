using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.CreditCards;
using FaweysBankingApp.Core.Application.Dtos.Api.SavingsAccounts;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;

namespace FaweysBankingApp.Core.Application.Features.Common
{
    public static class ApiResponseMapper
    {
        public static SavingsAccountResponseDto ToResponse(SavingsAccountDto dto) =>
            new()
            {
                Id = dto.Id,
                AccountNumber = dto.AccountNumber,
                ClientId = dto.ClientId,
                ClientFullName = dto.ClientFullName,
                Balance = dto.Balance,
                Type = EnumDisplay.For(dto.Type),
                Status = EnumDisplay.For(dto.Status),
                CreatedAt = dto.CreatedAt
            };

        public static SavingsAccountListItemDto ToListItem(
            SavingsAccountDto dto,
            string identification) =>
            new()
            {
                Id = dto.Id,
                AccountNumber = dto.AccountNumber,
                ClientId = dto.ClientId,
                ClientFullName = dto.ClientFullName,
                Identification = identification,
                Balance = dto.Balance,
                Type = EnumDisplay.For(dto.Type),
                Status = EnumDisplay.For(dto.Status),
                CreatedAt = dto.CreatedAt
            };

        public static AccountTransactionResponseDto ToResponse(AccountTransactionDto dto) =>
            new()
            {
                Id = dto.Id,
                Date = dto.Date,
                Amount = dto.Amount,
                TransactionType = EnumDisplay.For(dto.TransactionType),
                Origin = dto.Origin,
                Beneficiary = dto.Beneficiary,
                Status = EnumDisplay.For(dto.Status)
            };

        public static CreditCardResponseDto ToResponse(CreditCardDto dto) =>
            new()
            {
                Id = dto.Id,
                MaskedCardNumber = dto.MaskedCardNumber,
                LastFourDigits = dto.LastFourDigits,
                ClientId = dto.ClientId,
                ClientFullName = dto.ClientFullName,
                CreditLimit = dto.CreditLimit,
                AvailableCredit = dto.AvailableCredit,
                CurrentDebt = dto.CurrentDebt,
                ExpirationDate = dto.ExpirationDate,
                Status = EnumDisplay.For(dto.Status),
                CreatedAt = dto.CreatedAt
            };

        public static CreditCardConsumptionResponseDto ToResponse(
            CardConsumptionDto dto) =>
            new()
            {
                Id = dto.Id,
                Date = dto.Date,
                Amount = dto.Amount,
                CommerceName = dto.CommerceName,
                Status = EnumDisplay.For(dto.Status)
            };

        public static CreditCardDetailResponseDto ToDetail(CardDetailDto dto) =>
            new()
            {
                Id = dto.Card.Id,
                MaskedCardNumber = dto.Card.MaskedCardNumber,
                LastFourDigits = dto.Card.LastFourDigits,
                ClientId = dto.Card.ClientId,
                ClientFullName = dto.Card.ClientFullName,
                CreditLimit = dto.Card.CreditLimit,
                AvailableCredit = dto.Card.AvailableCredit,
                CurrentDebt = dto.Card.CurrentDebt,
                ExpirationDate = dto.Card.ExpirationDate,
                Status = EnumDisplay.For(dto.Card.Status),
                Consumptions = dto.Consumptions.Data
                    .Select(ToResponse)
                    .ToList()
            };
    }
}
