using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.CreditCards;
using FaweysBankingApp.Core.Application.Dtos.Api.Loans;
using FaweysBankingApp.Core.Application.Dtos.Api.SavingsAccounts;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Dtos.Loan;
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

        public static LoanResponseDto ToResponse(LoanDto dto) =>
            new()
            {
                Id = dto.Id,
                LoanNumber = dto.LoanNumber,
                ClientId = dto.ClientId,
                ClientFullName = dto.ClientFullName,
                CapitalAmount = dto.CapitalAmount,
                TotalInstallments = dto.TotalInstallments,
                PaidInstallments = dto.PaidInstallments,
                PendingAmount = dto.PendingAmount,
                AnnualInterestRate = dto.AnnualInterestRate,
                TermInMonths = dto.TermInMonths,
                MonthlyInstallment = dto.MonthlyInstallment,
                TotalAmountToPay = dto.TotalAmountToPay,
                Status = EnumDisplay.For(dto.Status),
                ClientPaymentStatus = dto.ClientIsLate ? "En mora" : "Al día",
                CreatedAt = dto.CreatedAt
            };

        public static LoanInstallmentResponseDto ToResponse(LoanInstallmentDto dto) =>
            new()
            {
                InstallmentNumber = dto.InstallmentNumber,
                DueDate = dto.DueDate,
                InstallmentAmount = dto.InstallmentAmount,
                InterestAmount = dto.InterestAmount,
                CapitalAmount = dto.CapitalAmount,
                PendingInstallmentAmount = dto.PendingAmount,
                PaymentStatus = EnumDisplay.For(dto.PaymentStatus),
                IsLate = dto.IsLate
            };

        public static LoanDetailResponseDto ToDetail(LoanDetailDto dto) =>
            new()
            {
                Id = dto.Loan.Id,
                LoanNumber = dto.Loan.LoanNumber,
                ClientId = dto.Loan.ClientId,
                ClientFullName = dto.Loan.ClientFullName,
                CapitalAmount = dto.Loan.CapitalAmount,
                AnnualInterestRate = dto.Loan.AnnualInterestRate,
                TermInMonths = dto.Loan.TermInMonths,
                MonthlyInstallment = dto.Loan.MonthlyInstallment,
                PendingAmount = dto.Loan.PendingAmount,
                Status = EnumDisplay.For(dto.Loan.Status),
                ClientPaymentStatus = dto.Loan.ClientIsLate ? "En mora" : "Al día",
                CreatedAt = dto.Loan.CreatedAt,
                Amortization = dto.Installments
                    .Select(ToResponse)
                    .ToList()
            };
    }
}
