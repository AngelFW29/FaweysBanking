using System.Linq.Expressions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public sealed class ReportServiceTests
    {
        private static readonly DateTime Now = new(2026, 12, 4, 15, 0, 0, DateTimeKind.Utc);

        private sealed class Harness
        {
            public Mock<ITransactionRepository> Transactions { get; } = new();
            public Mock<ISavingsAccountRepository> SavingsAccounts { get; } = new();
            public Mock<ILoanRepository> Loans { get; } = new();
            public Mock<ICreditCardRepository> CreditCards { get; } = new();
            public Mock<IUserQueryService> Users { get; } = new();
            public Mock<IClientDebtService> Debts { get; } = new();
            public Mock<IDateTimeProvider> Clock { get; } = new();

            public ReportService Sut { get; }

            public Harness(
                List<Transaction> transactions,
                List<SavingsAccount> savingsAccounts,
                List<Loan> loans,
                List<CreditCard> creditCards,
                int activeClients,
                int inactiveClients,
                decimal averageDebt)
            {
                Clock.SetupGet(clock => clock.UtcNow).Returns(Now);

                Transactions
                    .Setup(repo => repo.CountAsync(
                        It.IsAny<Expression<Func<Transaction, bool>>>(),
                        It.IsAny<CancellationToken>()))
                    .Returns((Expression<Func<Transaction, bool>> predicate, CancellationToken _) =>
                        Task.FromResult(predicate is null
                            ? transactions.Count
                            : transactions.Count(predicate.Compile())));

                SavingsAccounts
                    .Setup(repo => repo.CountAsync(
                        It.IsAny<Expression<Func<SavingsAccount, bool>>>(),
                        It.IsAny<CancellationToken>()))
                    .Returns((Expression<Func<SavingsAccount, bool>> predicate, CancellationToken _) =>
                        Task.FromResult(predicate is null
                            ? savingsAccounts.Count
                            : savingsAccounts.Count(predicate.Compile())));

                Loans
                    .Setup(repo => repo.CountAsync(
                        It.IsAny<Expression<Func<Loan, bool>>>(),
                        It.IsAny<CancellationToken>()))
                    .Returns((Expression<Func<Loan, bool>> predicate, CancellationToken _) =>
                        Task.FromResult(predicate is null
                            ? loans.Count
                            : loans.Count(predicate.Compile())));

                CreditCards
                    .Setup(repo => repo.CountAsync(
                        It.IsAny<Expression<Func<CreditCard, bool>>>(),
                        It.IsAny<CancellationToken>()))
                    .Returns((Expression<Func<CreditCard, bool>> predicate, CancellationToken _) =>
                        Task.FromResult(predicate is null
                            ? creditCards.Count
                            : creditCards.Count(predicate.Compile())));

                Users
                    .Setup(service => service.CountClientsAsync(true, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(activeClients);

                Users
                    .Setup(service => service.CountClientsAsync(false, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(inactiveClients);

                Debts
                    .Setup(service => service.GetAverageDebtOfActiveClientsAsync(
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(averageDebt);

                Sut = new ReportService(
                    Transactions.Object,
                    SavingsAccounts.Object,
                    Loans.Object,
                    CreditCards.Object,
                    Users.Object,
                    Debts.Object,
                    Clock.Object);
            }
        }

        [Fact]
        public async Task GetAdminDashboardAsync_CalculatesAllIndicators()
        {
            DateTime today = Now.Date;
            DateTime yesterday = today.AddDays(-1);

            List<Transaction> transactions =
            [
                Transaction(1, OperationType.Deposit, TransactionStatus.Approved, today.AddHours(9)),
                Transaction(2, OperationType.Withdrawal, TransactionStatus.Rejected, today.AddHours(10)),
                Transaction(3, OperationType.CreditCardPayment, TransactionStatus.Approved, yesterday.AddHours(11)),
                Transaction(4, OperationType.LoanPayment, TransactionStatus.Approved, today.AddHours(12)),
                Transaction(5, OperationType.CreditCardPayment, TransactionStatus.Rejected, today.AddHours(13)),
                Transaction(6, OperationType.CashAdvance, TransactionStatus.Approved, today.AddHours(14))
            ];

            List<SavingsAccount> savingsAccounts =
            [
                Savings(1, AccountStatus.Active),
                Savings(2, AccountStatus.Active),
                Savings(3, AccountStatus.Cancelled)
            ];

            List<Loan> loans =
            [
                Loan(1, LoanStatus.Active),
                Loan(2, LoanStatus.Active),
                Loan(3, LoanStatus.Active),
                Loan(4, LoanStatus.Completed)
            ];

            List<CreditCard> creditCards =
            [
                Card(1, CardStatus.Active),
                Card(2, CardStatus.Active),
                Card(3, CardStatus.Cancelled)
            ];

            ReportService sut = new Harness(
                transactions,
                savingsAccounts,
                loans,
                creditCards,
                activeClients: 4,
                inactiveClients: 2,
                averageDebt: 1250.50m).Sut;

            var result = await sut.GetAdminDashboardAsync();

            result.TotalHistoricalTransactions.Should().Be(6);
            result.TodayTransactions.Should().Be(5);
            result.TotalHistoricalPayments.Should().Be(2);
            result.TodayPayments.Should().Be(1);
            result.ActiveClients.Should().Be(4);
            result.InactiveClients.Should().Be(2);
            result.ActiveSavingsAccounts.Should().Be(2);
            result.ActiveLoans.Should().Be(3);
            result.ActiveCreditCards.Should().Be(2);
            result.TotalFinancialProducts.Should().Be(7);
            result.AverageDebtPerClient.Should().Be(1250.50m);
        }

        [Fact]
        public async Task GetAdminDashboardAsync_WhenNoData_ReturnsZeros()
        {
            ReportService sut = new Harness(
                transactions: [],
                savingsAccounts: [],
                loans: [],
                creditCards: [],
                activeClients: 0,
                inactiveClients: 0,
                averageDebt: 0m).Sut;

            var result = await sut.GetAdminDashboardAsync();

            result.TotalHistoricalTransactions.Should().Be(0);
            result.TodayTransactions.Should().Be(0);
            result.TotalHistoricalPayments.Should().Be(0);
            result.TodayPayments.Should().Be(0);
            result.ActiveClients.Should().Be(0);
            result.InactiveClients.Should().Be(0);
            result.TotalFinancialProducts.Should().Be(0);
            result.ActiveLoans.Should().Be(0);
            result.ActiveCreditCards.Should().Be(0);
            result.ActiveSavingsAccounts.Should().Be(0);
            result.AverageDebtPerClient.Should().Be(0m);
        }

        private static Transaction Transaction(
            int id,
            OperationType operation,
            TransactionStatus status,
            DateTime createdAt)
            => new()
            {
                Id = id,
                Operation = operation,
                Status = status,
                Origin = "origen",
                Beneficiary = "destino",
                CreatedAt = createdAt
            };

        private static SavingsAccount Savings(int id, AccountStatus status)
            => new()
            {
                Id = id,
                AccountNumber = $"100000{id:000}",
                ClientId = "client-1",
                Status = status
            };

        private static Loan Loan(int id, LoanStatus status)
            => new()
            {
                Id = id,
                LoanNumber = $"200000{id:000}",
                ClientId = "client-1",
                Status = status,
                CreatedByUserId = "admin-1"
            };

        private static CreditCard Card(int id, CardStatus status)
            => new()
            {
                Id = id,
                CardNumber = $"300000{id:000}",
                CvcHash = "hash",
                ExpirationDate = "12/30",
                ClientId = "client-1",
                CreatedByUserId = "admin-1",
                Status = status
            };
    }
}
