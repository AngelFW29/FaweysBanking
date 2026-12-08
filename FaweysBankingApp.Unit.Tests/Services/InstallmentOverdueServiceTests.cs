using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public sealed class InstallmentOverdueServiceTests
    {
        private static readonly DateTime Now =
            new(2026, 7, 15, 8, 30, 0, DateTimeKind.Utc);

        private readonly Mock<ILoanRepository> _loans = new();
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IDateTimeProvider> _dateTimeProvider = new();

        private InstallmentOverdueService CreateService()
        {
            _dateTimeProvider.SetupGet(provider => provider.UtcNow).Returns(Now);
            _unitOfWork
                .Setup(unitOfWork => unitOfWork.SaveChangesAsync())
                .Returns(Task.CompletedTask);

            return new InstallmentOverdueService(
                _loans.Object,
                _unitOfWork.Object,
                _dateTimeProvider.Object,
                NullLogger<InstallmentOverdueService>.Instance);
        }

        private static Loan ActiveLoan(int id = 1) =>
            new()
            {
                Id = id,
                LoanNumber = "123456789",
                ClientId = "client-1",
                CapitalAmount = 100000m,
                TermInMonths = 12,
                AnnualInterestRate = 12m,
                Status = LoanStatus.Active,
                CreatedByUserId = "admin-1"
            };

        private static LoanInstallment Installment(
            Loan loan,
            int number,
            DateTime dueDate,
            InstallmentPaymentStatus status,
            bool isLate = false) =>
            new()
            {
                Id = number,
                LoanId = loan.Id,
                Loan = loan,
                InstallmentNumber = number,
                DueDate = dueDate,
                InstallmentAmount = 8884.88m,
                InterestAmount = 1000m,
                CapitalAmount = 7884.88m,
                PendingAmount = status == InstallmentPaymentStatus.Paid ? 0m : 8884.88m,
                PaymentStatus = status,
                IsLate = isLate
            };

        [Fact]
        public async Task MarkOverdueInstallmentsAsync_MarksOverdueAndClearsPaid()
        {
            Loan active = ActiveLoan();
            Loan completed = ActiveLoan(2);
            completed.Status = LoanStatus.Completed;

            LoanInstallment overdueUnpaid =
                Installment(active, 1, Now.AddDays(-3), InstallmentPaymentStatus.Pending);
            LoanInstallment overduePartiallyPaid =
                Installment(active, 2, Now.AddDays(-1), InstallmentPaymentStatus.PartiallyPaid);
            LoanInstallment paidButFlagged =
                Installment(active, 3, Now.AddDays(-5), InstallmentPaymentStatus.Paid, isLate: true);
            LoanInstallment futurePending =
                Installment(active, 4, Now.AddDays(10), InstallmentPaymentStatus.Pending);
            LoanInstallment completedOverdue =
                Installment(completed, 5, Now.AddDays(-2), InstallmentPaymentStatus.Pending);

            LoanInstallment[] installments =
            [
                overdueUnpaid,
                overduePartiallyPaid,
                paidButFlagged,
                futurePending,
                completedOverdue
            ];

            _loans
                .Setup(repo => repo.GetInstallmentsForOverdueEvaluationAsync(
                    Now.Date,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(installments);

            InstallmentOverdueService service = CreateService();

            int updated = await service.MarkOverdueInstallmentsAsync();

            updated.Should().Be(3);
            overdueUnpaid.IsLate.Should().BeTrue();
            overduePartiallyPaid.IsLate.Should().BeTrue();
            paidButFlagged.IsLate.Should().BeFalse();
            futurePending.IsLate.Should().BeFalse();
            completedOverdue.IsLate.Should().BeFalse();

            _unitOfWork.Verify(
                unitOfWork => unitOfWork.SaveChangesAsync(),
                Times.Once);
        }

        [Fact]
        public async Task MarkOverdueInstallmentsAsync_WhenNothingChanges_DoesNotSave()
        {
            Loan active = ActiveLoan();

            LoanInstallment alreadyLate =
                Installment(active, 1, Now.AddDays(-3), InstallmentPaymentStatus.Pending, isLate: true);
            LoanInstallment futurePending =
                Installment(active, 2, Now.AddDays(10), InstallmentPaymentStatus.Pending);
            LoanInstallment paid =
                Installment(active, 3, Now.AddDays(-3), InstallmentPaymentStatus.Paid);

            _loans
                .Setup(repo => repo.GetInstallmentsForOverdueEvaluationAsync(
                    Now.Date,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync([alreadyLate, futurePending, paid]);

            InstallmentOverdueService service = CreateService();

            int updated = await service.MarkOverdueInstallmentsAsync();

            updated.Should().Be(0);
            alreadyLate.IsLate.Should().BeTrue();
            futurePending.IsLate.Should().BeFalse();
            paid.IsLate.Should().BeFalse();

            _unitOfWork.Verify(
                unitOfWork => unitOfWork.SaveChangesAsync(),
                Times.Never);
        }

        [Fact]
        public async Task MarkOverdueInstallmentsAsync_UsesTodayAsReferenceDate()
        {
            _loans
                .Setup(repo => repo.GetInstallmentsForOverdueEvaluationAsync(
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

            InstallmentOverdueService service = CreateService();

            await service.MarkOverdueInstallmentsAsync();

            _loans.Verify(
                repo => repo.GetInstallmentsForOverdueEvaluationAsync(
                    Now.Date,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}
