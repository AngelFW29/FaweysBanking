namespace FaweysBankingApp.Core.Domain.Common.Enums
{
    public enum OperationType
    {
        InitialBalance = 1,
        AdminCredit = 2,
        LoanDisbursement = 3,
        Deposit = 4,
        Withdrawal = 5,
        OwnTransfer = 6,
        ThirdPartyTransfer = 7,
        CreditCardPayment = 8,
        LoanPayment = 9,
        CashAdvance = 10,
        CommercePayment = 11,
        AccountCancellation = 12
    }
}