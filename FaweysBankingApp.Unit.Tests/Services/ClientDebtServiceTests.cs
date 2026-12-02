using System.Linq.Expressions;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public sealed class ClientDebtServiceTests
    {
        private sealed class Harness
        {
            public Mock<IGenericRepository<Loan>> Loans { get; } = new();
            public Mock<IGenericRepository<LoanInstallment>> Installments { get; } = new();
            public Mock<IGenericRepository<CreditCard>> Cards { get; } = new();
            public Mock<IUserQueryService> Users { get; } = new();

            public ClientDebtService Sut { get; }

            public Harness(
                List<Loan> loans,
                List<LoanInstallment> installments,
                List<CreditCard> cards)
            {
                Loans
                    .Setup(repo => repo.FindAsync(
                        It.IsAny<Expression<Func<Loan, bool>>>(),
                        It.IsAny<CancellationToken>()))
                    .Returns((Expression<Func<Loan, bool>> predicate,
                              CancellationToken _,
                              Expression<Func<Loan, object>>[] __) =>
                        Task.FromResult<IReadOnlyList<Loan>>(
                            loans.Where(predicate.Compile()).ToList()));

                Installments
                    .Setup(repo => repo.FindAsync(
                        It.IsAny<Expression<Func<LoanInstallment, bool>>>(),
                        It.IsAny<CancellationToken>()))
                    .Returns((Expression<Func<LoanInstallment, bool>> predicate,
                              CancellationToken _,
                              Expression<Func<LoanInstallment, object>>[] __) =>
                        Task.FromResult<IReadOnlyList<LoanInstallment>>(
                            installments.Where(predicate.Compile()).ToList()));

                Cards
                    .Setup(repo => repo.FindAsync(
                        It.IsAny<Expression<Func<CreditCard, bool>>>(),
                        It.IsAny<CancellationToken>()))
                    .Returns((Expression<Func<CreditCard, bool>> predicate,
                              CancellationToken _,
                              Expression<Func<CreditCard, object>>[] __) =>
                        Task.FromResult<IReadOnlyList<CreditCard>>(
                            cards.Where(predicate.Compile()).ToList()));

                Sut = new ClientDebtService(
                    Loans.Object,
                    Installments.Object,
                    Cards.Object,
                    Users.Object);
            }
        }

        private static Loan Loan(int id, string clientId, LoanStatus status)
            => new()
            {
                Id = id,
                LoanNumber = $"200000{id:000}",
                ClientId = clientId,
                Status = status,
                CreatedByUserId = "admin-1"
            };

        private static LoanInstallment Installment(
            int id, int loanId, decimal pending, InstallmentPaymentStatus status)
            => new()
            {
                Id = id,
                LoanId = loanId,
                InstallmentNumber = id,
                PendingAmount = pending,
                PaymentStatus = status
            };

        private static CreditCard Card(int id, string clientId, decimal debt, CardStatus status)
            => new()
            {
                Id = id,
                CardNumber = $"400000000000{id:0000}",
                CvcHash = new string('a', 64),
                ExpirationDate = "01/30",
                ClientId = clientId,
                CreatedByUserId = "admin-1",
                CurrentDebt = debt,
                Status = status
            };

        [Fact]
        public async Task GetTotalDebtByClientIdsAsync_SumsActiveLoansAndActiveCards()
        {
            var harness = new Harness(
                [
                    Loan(1, "c1", LoanStatus.Active),
                    Loan(2, "c1", LoanStatus.Completed)
                ],
                [
                    Installment(1, 1, 60m, InstallmentPaymentStatus.Pending),
                    Installment(2, 1, 40m, InstallmentPaymentStatus.PartiallyPaid),
                    Installment(3, 2, 500m, InstallmentPaymentStatus.Pending)
                ],
                [
                    Card(1, "c1", 30m, CardStatus.Active),
                    Card(2, "c1", 999m, CardStatus.Cancelled)
                ]);

            IReadOnlyDictionary<string, decimal> debts =
                await harness.Sut.GetTotalDebtByClientIdsAsync(["c1"]);

            debts["c1"].Should().Be(130m);
        }

        [Fact]
        public async Task GetTotalDebtByClientIdsAsync_IncludesRequestedIdsWithZero()
        {
            var harness = new Harness([], [], []);

            IReadOnlyDictionary<string, decimal> debts =
                await harness.Sut.GetTotalDebtByClientIdsAsync(["c1", "c2"]);

            debts.Should().HaveCount(2);
            debts["c1"].Should().Be(0m);
            debts["c2"].Should().Be(0m);
        }

        [Fact]
        public async Task GetTotalDebtByClientIdAsync_ReturnsSingleClientDebt()
        {
            var harness = new Harness([], [], [Card(1, "c1", 75.555m, CardStatus.Active)]);

            decimal debt = await harness.Sut.GetTotalDebtByClientIdAsync("c1");

            debt.Should().Be(75.56m);
        }

        [Fact]
        public async Task GetAverageDebtOfActiveClientsAsync_DividesByAllActiveClients()
        {
            var harness = new Harness([], [], [Card(1, "c1", 100m, CardStatus.Active)]);

            harness.Users
                .Setup(users => users.GetActiveClientsAsync(null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    new ClientSummaryDto { ClientId = "c1", IsActive = true },
                    new ClientSummaryDto { ClientId = "c2", IsActive = true },
                    new ClientSummaryDto { ClientId = "c3", IsActive = true }
                ]);

            decimal average = await harness.Sut.GetAverageDebtOfActiveClientsAsync();

            average.Should().Be(33.33m);
        }

        [Fact]
        public async Task GetAverageDebtOfActiveClientsAsync_WithoutActiveClients_ReturnsZero()
        {
            var harness = new Harness([], [], []);

            harness.Users
                .Setup(users => users.GetActiveClientsAsync(null, It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

            (await harness.Sut.GetAverageDebtOfActiveClientsAsync()).Should().Be(0m);
        }

        [Fact]
        public async Task GetTotalDebtByClientIdsAsync_QueriesOncePerBatch()
        {
            var harness = new Harness([], [], []);

            IEnumerable<string> ids = Enumerable
                .Range(0, 1500)
                .Select(index => $"client-{index}");

            await harness.Sut.GetTotalDebtByClientIdsAsync(ids);

            harness.Loans.Verify(
                repo => repo.FindAsync(
                    It.IsAny<Expression<Func<Loan, bool>>>(),
                    It.IsAny<CancellationToken>()),
                Times.Exactly(2));

            harness.Cards.Verify(
                repo => repo.FindAsync(
                    It.IsAny<Expression<Func<CreditCard, bool>>>(),
                    It.IsAny<CancellationToken>()),
                Times.Exactly(2));
        }
    }
}
