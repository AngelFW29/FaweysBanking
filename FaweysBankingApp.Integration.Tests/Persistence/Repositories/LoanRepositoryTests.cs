using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Integration.Tests.Persistence.Repositories
{
    public sealed class LoanRepositoryTests : IDisposable
    {
        private readonly FaweysBankingAppContext _context;
        private readonly LoanRepository _repository;

        public LoanRepositoryTests()
        {
            DbContextOptions<FaweysBankingAppContext> options =
                new DbContextOptionsBuilder<FaweysBankingAppContext>()
                    .UseInMemoryDatabase($"LoanRepositoryTests_{Guid.NewGuid()}")
                    .Options;

            _context = new FaweysBankingAppContext(options);
            _repository = new LoanRepository(_context);
        }

        public void Dispose() => _context.Dispose();

        private async Task SeedAsync()
        {
            _context.Loans.AddRange(
                Loan(1, "c1", LoanStatus.Active, new DateTime(2026, 1, 1)),
                Loan(2, "c1", LoanStatus.Completed, new DateTime(2026, 1, 2)),
                Loan(3, "c2", LoanStatus.Active, new DateTime(2026, 1, 3)),
                Loan(4, "c2", LoanStatus.Completed, new DateTime(2026, 1, 4)));

            _context.LoanInstallments.AddRange(
                Installment(1, 1, 1, InstallmentPaymentStatus.Pending),
                Installment(2, 1, 2, InstallmentPaymentStatus.Paid),
                Installment(3, 3, 1, InstallmentPaymentStatus.Pending));

            await _context.SaveChangesAsync();
        }

        private static Loan Loan(
            int id,
            string clientId,
            LoanStatus status,
            DateTime createdAt)
            => new()
            {
                Id = id,
                LoanNumber = id.ToString().PadLeft(9, '0'),
                ClientId = clientId,
                CapitalAmount = 10000m,
                TermInMonths = 12,
                AnnualInterestRate = 12m,
                Status = status,
                CreatedByUserId = "admin-1",
                CreatedAt = createdAt
            };

        private static LoanInstallment Installment(
            int id,
            int loanId,
            int number,
            InstallmentPaymentStatus status)
            => new()
            {
                Id = id,
                LoanId = loanId,
                InstallmentNumber = number,
                DueDate = new DateTime(2026, 2, 1).AddMonths(number),
                InstallmentAmount = 1000m,
                InterestAmount = 100m,
                CapitalAmount = 900m,
                PendingAmount = status == InstallmentPaymentStatus.Paid ? 0m : 1000m,
                PaymentStatus = status,
                IsLate = false
            };

        private static LoanInstallment Overdue(
            int id,
            int loanId,
            int number,
            DateTime dueDate,
            InstallmentPaymentStatus status,
            bool isLate)
            => new()
            {
                Id = id,
                LoanId = loanId,
                InstallmentNumber = number,
                DueDate = dueDate,
                InstallmentAmount = 1000m,
                InterestAmount = 100m,
                CapitalAmount = 900m,
                PendingAmount = status == InstallmentPaymentStatus.Paid ? 0m : 1000m,
                PaymentStatus = status,
                IsLate = isLate
            };

        [Fact]
        public async Task GetPagedAsync_FiltersByClientAndStatus()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                1, 20, "c1", LoanStatus.Active, activeFirst: false);

            page.Data.Should().ContainSingle();
            page.Data[0].Id.Should().Be(1);
            page.TotalRecords.Should().Be(1);
        }

        [Fact]
        public async Task GetPagedAsync_ActiveFirst_OrdersActiveBeforeCompletedThenNewest()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                1, 20, "c2", null, activeFirst: true);

            page.Data.Select(loan => loan.Id).Should().Equal(3, 4);
        }

        [Fact]
        public async Task GetPagedAsync_NormalOrder_NewestFirst()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                1, 20, null, null, activeFirst: false);

            page.Data.Select(loan => loan.Id).Should().Equal(4, 3, 2, 1);
        }

        [Fact]
        public async Task GetPagedAsync_AppliesPagination()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                2, 2, null, null, activeFirst: false);

            page.Page.Should().Be(2);
            page.PageSize.Should().Be(2);
            page.TotalRecords.Should().Be(4);
            page.TotalPages.Should().Be(2);
            page.Data.Select(loan => loan.Id).Should().Equal(2, 1);
        }

        [Fact]
        public async Task ClientHasActiveLoanAsync_ReturnsExpectedValue()
        {
            await SeedAsync();

            (await _repository.ClientHasActiveLoanAsync("c1")).Should().BeTrue();
            (await _repository.ClientHasActiveLoanAsync("unknown")).Should().BeFalse();
        }

        [Fact]
        public async Task GetClientIdsWithActiveLoanAsync_ReturnsDistinctActiveClients()
        {
            await SeedAsync();

            IReadOnlyList<string> clients =
                await _repository.GetClientIdsWithActiveLoanAsync();

            clients.Should().BeEquivalentTo(["c1", "c2"]);
        }

        [Fact]
        public async Task GetWithInstallmentsAsync_IncludesInstallments()
        {
            await SeedAsync();

            Loan? loan = await _repository.GetWithInstallmentsAsync(1);

            loan.Should().NotBeNull();
            loan!.Installments.Should().HaveCount(2);
            loan.Installments.Select(item => item.InstallmentNumber)
                .Should().BeEquivalentTo([1, 2]);
        }

        [Fact]
        public async Task GetInstallmentsByLoanIdsAsync_FiltersByLoan()
        {
            await SeedAsync();

            IReadOnlyList<LoanInstallment> installments =
                await _repository.GetInstallmentsByLoanIdsAsync([1, 3]);

            installments.Should().HaveCount(3);
        }

        [Fact]
        public async Task GetInstallmentsForOverdueEvaluationAsync_ReturnsOverdueUnpaidAndFlagged()
        {
            DateTime reference = new(2026, 3, 15);

            _context.Loans.AddRange(
                Loan(10, "c10", LoanStatus.Active, new DateTime(2026, 1, 1)),
                Loan(11, "c11", LoanStatus.Active, new DateTime(2026, 1, 2)));

            _context.LoanInstallments.AddRange(
                Overdue(10, 10, 1, new DateTime(2026, 3, 1),
                    InstallmentPaymentStatus.Pending, isLate: false),
                Overdue(11, 10, 2, new DateTime(2026, 3, 1),
                    InstallmentPaymentStatus.Paid, isLate: false),
                Overdue(12, 10, 3, new DateTime(2026, 4, 1),
                    InstallmentPaymentStatus.Pending, isLate: false),
                Overdue(13, 11, 1, new DateTime(2026, 4, 1),
                    InstallmentPaymentStatus.Paid, isLate: true),
                Overdue(14, 11, 2, new DateTime(2026, 3, 1),
                    InstallmentPaymentStatus.PartiallyPaid, isLate: false));

            await _context.SaveChangesAsync();

            IReadOnlyList<LoanInstallment> installments =
                await _repository.GetInstallmentsForOverdueEvaluationAsync(reference);

            installments.Select(item => item.Id)
                .Should().BeEquivalentTo([10, 13, 14]);
            installments.Should().OnlyContain(item => item.Loan != null);
        }
    }
}
