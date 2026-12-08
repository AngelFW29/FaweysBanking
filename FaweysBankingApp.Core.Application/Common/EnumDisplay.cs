using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.Common
{
    public static class EnumDisplay
    {
        public static string For(TransactionType value) => value switch
        {
            TransactionType.Debit => "DÉBITO",
            TransactionType.Credit => "CRÉDITO",
            _ => value.ToString()
        };

        public static string For(TransactionStatus value) => value switch
        {
            TransactionStatus.Approved => "APROBADA",
            TransactionStatus.Rejected => "RECHAZADA",
            _ => value.ToString()
        };

        public static string For(AccountType value) => value switch
        {
            AccountType.Primary => "Principal",
            AccountType.Secondary => "Secundaria",
            _ => value.ToString()
        };

        public static string For(AccountStatus value) => value switch
        {
            AccountStatus.Active => "Activa",
            AccountStatus.Cancelled => "Cancelada",
            _ => value.ToString()
        };

        public static string For(CardStatus value) => value switch
        {
            CardStatus.Active => "Activa",
            CardStatus.Cancelled => "Cancelada",
            _ => value.ToString()
        };

        public static string For(ConsumptionStatus value) => value switch
        {
            ConsumptionStatus.Approved => "APROBADO",
            ConsumptionStatus.Rejected => "RECHAZADO",
            _ => value.ToString()
        };

        public static string For(LoanStatus value) => value switch
        {
            LoanStatus.Active => "Activo",
            LoanStatus.Completed => "Completado",
            _ => value.ToString()
        };

        public static string For(InstallmentPaymentStatus value) => value switch
        {
            InstallmentPaymentStatus.Pending => "Pendiente",
            InstallmentPaymentStatus.PartiallyPaid => "Parcialmente pagada",
            InstallmentPaymentStatus.Paid => "Pagada",
            _ => value.ToString()
        };
    }
}