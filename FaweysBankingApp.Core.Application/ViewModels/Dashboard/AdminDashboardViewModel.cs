namespace FaweysBankingApp.Core.Application.ViewModels.Dashboard
{
    public sealed class AdminDashboardViewModel
    {
        public int TotalHistoricalTransactions { get; set; }
        public int TodayTransactions { get; set; }
        public int TotalHistoricalPayments { get; set; }
        public int TodayPayments { get; set; }
        public int ActiveClients { get; set; }
        public int InactiveClients { get; set; }
        public int TotalFinancialProducts { get; set; }
        public int ActiveLoans { get; set; }
        public int ActiveCreditCards { get; set; }
        public int ActiveSavingsAccounts { get; set; }
        public decimal AverageDebtPerClient { get; set; }
    }
}
