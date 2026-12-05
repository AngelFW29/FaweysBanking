using FaweysBankingApp.Core.Application.Dtos.Dashboard;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;

namespace FaweysBankingApp.Core.Application.Services
{
    public sealed class ReportService : IReportService
    {
        private readonly ITransactionRepository _transactions;
        private readonly ISavingsAccountRepository _savingsAccounts;
        private readonly ILoanRepository _loans;
        private readonly ICreditCardRepository _creditCards;
        private readonly IUserQueryService _userQueryService;
        private readonly IClientDebtService _clientDebtService;
        private readonly IDateTimeProvider _dateTimeProvider;

        public ReportService(
            ITransactionRepository transactions,
            ISavingsAccountRepository savingsAccounts,
            ILoanRepository loans,
            ICreditCardRepository creditCards,
            IUserQueryService userQueryService,
            IClientDebtService clientDebtService,
            IDateTimeProvider dateTimeProvider)
        {
            _transactions = transactions
                ?? throw new ArgumentNullException(nameof(transactions));
            _savingsAccounts = savingsAccounts
                ?? throw new ArgumentNullException(nameof(savingsAccounts));
            _loans = loans
                ?? throw new ArgumentNullException(nameof(loans));
            _creditCards = creditCards
                ?? throw new ArgumentNullException(nameof(creditCards));
            _userQueryService = userQueryService
                ?? throw new ArgumentNullException(nameof(userQueryService));
            _clientDebtService = clientDebtService
                ?? throw new ArgumentNullException(nameof(clientDebtService));
            _dateTimeProvider = dateTimeProvider
                ?? throw new ArgumentNullException(nameof(dateTimeProvider));
        }

        public async Task<AdminDashboardDto> GetAdminDashboardAsync(
            CancellationToken cancellationToken = default)
        {
            DateTime today = _dateTimeProvider.UtcNow.Date;
            DateTime tomorrow = today.AddDays(1);

            int totalHistoricalTransactions = await _transactions.CountAsync(
                cancellationToken: cancellationToken);

            int todayTransactions = await _transactions.CountAsync(
                transaction => transaction.CreatedAt >= today &&
                               transaction.CreatedAt < tomorrow,
                cancellationToken);

            int totalHistoricalPayments = await _transactions.CountAsync(
                transaction => transaction.Status == TransactionStatus.Approved &&
                               (transaction.Operation == OperationType.CreditCardPayment ||
                                transaction.Operation == OperationType.LoanPayment),
                cancellationToken);

            int todayPayments = await _transactions.CountAsync(
                transaction => transaction.Status == TransactionStatus.Approved &&
                               (transaction.Operation == OperationType.CreditCardPayment ||
                                transaction.Operation == OperationType.LoanPayment) &&
                               transaction.CreatedAt >= today &&
                               transaction.CreatedAt < tomorrow,
                cancellationToken);

            int activeClients = await _userQueryService.CountClientsAsync(
                isActive: true,
                cancellationToken: cancellationToken);

            int inactiveClients = await _userQueryService.CountClientsAsync(
                isActive: false,
                cancellationToken: cancellationToken);

            int activeSavingsAccounts = await _savingsAccounts.CountAsync(
                account => account.Status == AccountStatus.Active,
                cancellationToken);

            int activeLoans = await _loans.CountAsync(
                loan => loan.Status == LoanStatus.Active,
                cancellationToken);

            int activeCreditCards = await _creditCards.CountAsync(
                card => card.Status == CardStatus.Active,
                cancellationToken);

            int totalFinancialProducts =
                activeSavingsAccounts + activeLoans + activeCreditCards;

            decimal averageDebtPerClient =
                await _clientDebtService.GetAverageDebtOfActiveClientsAsync(
                    cancellationToken);

            return new AdminDashboardDto
            {
                TotalHistoricalTransactions = totalHistoricalTransactions,
                TodayTransactions = todayTransactions,
                TotalHistoricalPayments = totalHistoricalPayments,
                TodayPayments = todayPayments,
                ActiveClients = activeClients,
                InactiveClients = inactiveClients,
                TotalFinancialProducts = totalFinancialProducts,
                ActiveLoans = activeLoans,
                ActiveCreditCards = activeCreditCards,
                ActiveSavingsAccounts = activeSavingsAccounts,
                AverageDebtPerClient = averageDebtPerClient
            };
        }
    }
}
