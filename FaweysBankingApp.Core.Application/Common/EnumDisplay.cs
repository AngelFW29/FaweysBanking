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
    }
}