using System.Linq.Expressions;
using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Common.Messages;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Mappings.EntitiesAndDtos;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public sealed class LoanServiceTests
    {
        private const string ClientId = "c1";
        private const string LoanNumber = "123456789";

        private static readonly DateTime Now =
            new(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);

        private sealed class Harness
        {
            public Mock<ILoanRepository> Loans { get; } = new();
            public Mock<IGenericRepository<LoanInstallment>> Installments { get; } = new();
            public Mock<ISavingsAccountRepository> Accounts { get; } = new();
            public Mock<IGenericRepository<Transaction>> Transactions { get; } = new();
            public Mock<IUnitOfWork> UnitOfWork { get; } = new();
            public Mock<IUserQueryService> Users { get; } = new();
            public Mock<ICurrentUserService> CurrentUser { get; } = new();
            public Mock<IProductNumberGenerator> Numbers { get; } = new();
            public Mock<IEmailService> Email { get; } = new();
            public Mock<IDateTimeProvider> Clock { get; } = new();
            public Mock<IClientDebtService> Debts { get; } = new();

            public IMapper Mapper { get; } = new MapperConfiguration(
                    configuration => configuration.AddProfile<LoanEntityProfile>(),
                    NullLoggerFactory.Instance)
                .CreateMapper();

            public LoanService Sut { get; }

            public Harness()
            {
                CurrentUser.SetupGet(current => current.UserId).Returns("admin-1");
                CurrentUser.SetupGet(current => current.Role).Returns("Administrador");
                CurrentUser.SetupGet(current => current.CorrelationId).Returns("corr-1");

                Clock.SetupGet(clock => clock.UtcNow).Returns(Now);

                UnitOfWork
                    .Setup(unit => unit.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
                    .Returns<Func<Task>>(action => action());

                UnitOfWork
                    .Setup(unit => unit.SaveChangesAsync())
                    .Returns(Task.CompletedTask);

                UnitOfWork
                    .Setup(unit => unit.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
                    .Returns<Func<Task>>(action => action());

                Numbers
                    .Setup(generator => generator.GenerateLoanNumberAsync(It.IsAny<CancellationToken>()))
                    .ReturnsAsync(LoanNumber);

                Users
                    .Setup(users => users.GetClientByIdAsync(ClientId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(Client());

                Users
                    .Setup(users => users.GetNamesByIdsAsync(
                        It.IsAny<IEnumerable<string>>(),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new Dictionary<string, string> { [ClientId] = "Ana Uno" });

                Loans
                    .Setup(repository => repository.ClientHasActiveLoanAsync(
                        It.IsAny<string>(),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(false);

                Debts
                    .Setup(service => service.GetTotalDebtByClientIdAsync(
                        It.IsAny<string>(),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(0m);

                Debts
                    .Setup(service => service.GetAverageDebtOfActiveClientsAsync(
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(100000m);

                Accounts
                    .Setup(repository => repository.GetTrackedActivePrimaryByClientAsync(
                        It.IsAny<string>(),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(Account());

                Email
                    .Setup(service => service.SendAsync(
                        It.IsAny<string>(),
                        It.IsAny<string>(),
                        It.IsAny<string>(),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(true);

                Sut = new LoanService(
                    Loans.Object,
                    Installments.Object,
                    Accounts.Object,
                    Transactions.Object,
                    UnitOfWork.Object,
                    Users.Object,
                    CurrentUser.Object,
                    Numbers.Object,
                    Email.Object,
                    Clock.Object,
                    Debts.Object,
                    Mapper,
                    Mock.Of<ILogger<LoanService>>());
            }
        }

        private static ClientSummaryDto Client(bool isActive = true)
            => new()
            {
                ClientId = ClientId,
                IdCard = "001-0000000-1",
                FirstName = "Ana",
                LastName = "Uno",
                Email = "ana@example.com",
                IsActive = isActive
            };

        private static SavingsAccount Account()
            => new()
            {
                Id = 20,
                AccountNumber = "987654321",
                Balance = 1000m,
                Type = AccountType.Primary,
                Status = AccountStatus.Active,
                ClientId = ClientId,
                CreatedByUserId = "admin-1"
            };

        private static LoanInstallment Installment(
            int number,
            DateTime dueDate,
            InstallmentPaymentStatus status,
            decimal amount = 1000m,
            decimal capital = 900m,
            decimal pending = 1000m,
            int loanId = 30)
            => new()
            {
                Id = number,
                LoanId = loanId,
                InstallmentNumber = number,
                DueDate = dueDate,
                InstallmentAmount = amount,
                InterestAmount = amount - capital,
                CapitalAmount = capital,
                PendingAmount = pending,
                PaymentStatus = status,
                IsLate = false
            };

        [Fact]
        public async Task GetPagedAsync_WhenClientDoesNotExist_ThrowsBusinessException()
        {
            Harness harness = new();
            harness.Users
                .Setup(users => users.GetClientByIdCardAsync(
                    "000",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClientSummaryDto?)null);

            Func<Task> action = () => harness.Sut.GetPagedAsync(new LoanFilterDto
            {
                IdCard = "000"
            });

            await action.Should().ThrowAsync<BusinessException>()
                .WithMessage(LoanMessages.ClientNotFoundByIdCard);
        }

        [Fact]
        public async Task GetPagedAsync_WhenClientHasNoLoans_ThrowsBusinessException()
        {
            Harness harness = new();
            harness.Users
                .Setup(users => users.GetClientByIdCardAsync(
                    "001",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Client());

            harness.Loans
                .Setup(repository => repository.ExistsAsync(
                    It.IsAny<Expression<Func<Loan, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            Func<Task> action = () => harness.Sut.GetPagedAsync(new LoanFilterDto
            {
                IdCard = "001"
            });

            await action.Should().ThrowAsync<BusinessException>()
                .WithMessage(LoanMessages.ClientWithoutLoans);
        }

        [Fact]
        public async Task GetPagedAsync_MapsComputedFields()
        {
            Harness harness = new();

            Loan loan = new()
            {
                Id = 30,
                LoanNumber = LoanNumber,
                ClientId = ClientId,
                CapitalAmount = 12000m,
                TermInMonths = 12,
                AnnualInterestRate = 0m,
                Status = LoanStatus.Active,
                CreatedByUserId = "admin-1",
                CreatedAt = Now.AddMonths(-2)
            };

            harness.Loans
                .Setup(repository => repository.GetPagedAsync(
                    1,
                    20,
                    null,
                    LoanStatus.Active,
                    false,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<Loan>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 1,
                    Data = [loan]
                });

            harness.Loans
                .Setup(repository => repository.GetInstallmentsByLoanIdsAsync(
                    It.IsAny<IEnumerable<int>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    Installment(1, Now.AddMonths(-1), InstallmentPaymentStatus.Paid, pending: 0m),
                    Installment(2, Now.AddDays(-5), InstallmentPaymentStatus.Pending)
                ]);

            PagedResult<LoanDto> page = await harness.Sut.GetPagedAsync(new LoanFilterDto());

            page.TotalRecords.Should().Be(1);
            page.Data[0].ClientFullName.Should().Be("Ana Uno");
            page.Data[0].PaidInstallments.Should().Be(1);
            page.Data[0].TotalInstallments.Should().Be(12);
            page.Data[0].PendingAmount.Should().Be(1000m);
            page.Data[0].ClientIsLate.Should().BeTrue();
        }

        [Fact]
        public async Task ValidateSelectedClientAsync_WhenClientHasActiveLoan_Throws()
        {
            Harness harness = new();
            harness.Loans
                .Setup(repository => repository.ClientHasActiveLoanAsync(
                    ClientId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            Func<Task> action = () => harness.Sut.ValidateSelectedClientAsync(ClientId);

            await action.Should().ThrowAsync<BusinessException>()
                .WithMessage(LoanMessages.ClientHasActiveLoan);
        }

        [Fact]
        public async Task CreateAsync_WhenClientHasNoPrimaryAccount_Throws()
        {
            Harness harness = new();
            harness.Accounts
                .Setup(repository => repository.GetTrackedActivePrimaryByClientAsync(
                    ClientId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((SavingsAccount?)null);

            Func<Task> action = () => harness.Sut.CreateAsync(new SaveLoanDto
            {
                ClientId = ClientId,
                TermInMonths = 12,
                Amount = 1200m,
                AnnualInterestRate = 0m
            });

            await action.Should().ThrowAsync<BusinessException>()
                .WithMessage(LoanMessages.NoPrimaryAccount);
        }

        [Fact]
        public async Task CreateAsync_CreatesLoanInstallmentsAndDisbursement()
        {
            Harness harness = new();

            Loan? createdLoan = null;
            List<LoanInstallment>? createdInstallments = null;

            harness.Loans
                .Setup(repository => repository.AddAsync(
                    It.IsAny<Loan>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Loan, CancellationToken>((loan, _) =>
                {
                    loan.Id = 30;
                    createdLoan = loan;
                })
                .Returns(Task.CompletedTask);

            harness.Installments
                .Setup(repository => repository.AddRangeAsync(
                    It.IsAny<IEnumerable<LoanInstallment>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<IEnumerable<LoanInstallment>, CancellationToken>(
                    (items, _) => createdInstallments = items.ToList())
                .Returns(Task.CompletedTask);

            LoanOperationResultDto result = await harness.Sut.CreateAsync(new SaveLoanDto
            {
                ClientId = ClientId,
                TermInMonths = 12,
                Amount = 1200m,
                AnnualInterestRate = 0m
            });

            result.RequiresConfirmation.Should().BeFalse();
            result.NotificationSent.Should().BeTrue();
            result.Loan.Should().NotBeNull();
            result.Loan!.LoanNumber.Should().Be(LoanNumber);

            createdLoan.Should().NotBeNull();
            createdLoan!.Status.Should().Be(LoanStatus.Active);
            createdLoan.CapitalAmount.Should().Be(1200m);
            createdLoan.CreatedByUserId.Should().Be("admin-1");

            createdInstallments.Should().NotBeNull();
            createdInstallments!.Should().HaveCount(12);
            createdInstallments.Sum(item => item.InstallmentAmount).Should().Be(1200m);
            createdInstallments.Should().OnlyContain(item =>
                item.PaymentStatus == InstallmentPaymentStatus.Pending &&
                !item.IsLate);

            harness.Accounts.Verify(repository => repository.UpdateAsync(
                It.Is<SavingsAccount>(account => account.Balance == 2200m),
                It.IsAny<CancellationToken>()), Times.Once);

            harness.Transactions.Verify(repository => repository.AddAsync(
                It.Is<Transaction>(transaction =>
                    transaction.Type == TransactionType.Credit &&
                    transaction.Operation == OperationType.LoanDisbursement &&
                    transaction.Amount == 1200m),
                It.IsAny<CancellationToken>()), Times.Once);

            harness.Email.Verify(service => service.SendAsync(
                "ana@example.com",
                LoanMessages.ApprovedEmailSubject,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WhenProjectedDebtExceedsAverage_RequiresConfirmation()
        {
            Harness harness = new();
            harness.Debts
                .Setup(service => service.GetAverageDebtOfActiveClientsAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1000m);

            LoanOperationResultDto result = await harness.Sut.CreateAsync(new SaveLoanDto
            {
                ClientId = ClientId,
                TermInMonths = 12,
                Amount = 5000m,
                AnnualInterestRate = 0m
            });

            result.RequiresConfirmation.Should().BeTrue();
            result.WarningMessage.Should().Be(LoanMessages.HighRiskProjected);
            result.Loan.Should().BeNull();

            harness.Loans.Verify(repository => repository.AddAsync(
                It.IsAny<Loan>(),
                It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenCurrentDebtExceedsAverage_ReportsCurrentRisk()
        {
            Harness harness = new();
            harness.Debts
                .Setup(service => service.GetTotalDebtByClientIdAsync(
                    ClientId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(2000m);
            harness.Debts
                .Setup(service => service.GetAverageDebtOfActiveClientsAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1000m);

            LoanOperationResultDto result = await harness.Sut.CreateAsync(new SaveLoanDto
            {
                ClientId = ClientId,
                TermInMonths = 12,
                Amount = 100m,
                AnnualInterestRate = 0m
            });

            result.RequiresConfirmation.Should().BeTrue();
            result.WarningMessage.Should().Be(LoanMessages.HighRiskCurrent);
        }

        [Fact]
        public async Task CreateAsync_WhenEmailFails_KeepsLoanAndReportsWarning()
        {
            Harness harness = new();
            harness.Email
                .Setup(service => service.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            harness.Loans
                .Setup(repository => repository.AddAsync(
                    It.IsAny<Loan>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Loan, CancellationToken>((loan, _) => loan.Id = 30)
                .Returns(Task.CompletedTask);

            LoanOperationResultDto result = await harness.Sut.CreateAsync(new SaveLoanDto
            {
                ClientId = ClientId,
                TermInMonths = 6,
                Amount = 600m,
                AnnualInterestRate = 0m
            });

            result.Loan.Should().NotBeNull();
            result.NotificationSent.Should().BeFalse();
        }

        [Fact]
        public async Task UpdateRateAsync_RecalculatesOnlyFuturePendingInstallments()
        {
            Harness harness = new();

            List<LoanInstallment> installments =
            [
                Installment(1, Now.AddMonths(-2), InstallmentPaymentStatus.Paid, pending: 0m),
                Installment(2, Now.AddMonths(1), InstallmentPaymentStatus.PartiallyPaid, pending: 400m),
                Installment(3, Now.AddMonths(-1), InstallmentPaymentStatus.Pending, capital: 800m),
                Installment(4, Now.AddMonths(2), InstallmentPaymentStatus.Pending, capital: 900m),
                Installment(5, Now.AddMonths(3), InstallmentPaymentStatus.Pending, capital: 900m)
            ];

            Loan loan = new()
            {
                Id = 30,
                LoanNumber = LoanNumber,
                ClientId = ClientId,
                CapitalAmount = 5000m,
                TermInMonths = 5,
                AnnualInterestRate = 10m,
                Status = LoanStatus.Active,
                CreatedByUserId = "admin-1",
                CreatedAt = Now.AddMonths(-3),
                Installments = installments
            };

            harness.Loans
                .Setup(repository => repository.GetWithInstallmentsAsync(
                    30,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(loan);

            harness.Loans
                .Setup(repository => repository.UpdateAsync(
                    It.IsAny<Loan>(),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            LoanOperationResultDto result = await harness.Sut.UpdateRateAsync(
                30,
                new UpdateLoanRateDto { AnnualInterestRate = 12m });

            loan.AnnualInterestRate.Should().Be(12m);
            result.NotificationSent.Should().BeTrue();

            installments[0].InstallmentAmount.Should().Be(1000m);
            installments[1].InstallmentAmount.Should().Be(1000m);
            installments[2].InstallmentAmount.Should().Be(1000m);
            installments[2].CapitalAmount.Should().Be(800m);

            installments[3].InstallmentAmount.Should().Be(913.52m);
            installments[3].CapitalAmount.Should().Be(895.52m);
            installments[4].InstallmentAmount.Should().Be(913.52m);

            harness.Email.Verify(service => service.SendAsync(
                "ana@example.com",
                LoanMessages.RateUpdatedEmailSubject,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateRateAsync_WhenNoFuturePendingInstallments_Throws()
        {
            Harness harness = new();

            Loan loan = new()
            {
                Id = 30,
                LoanNumber = LoanNumber,
                ClientId = ClientId,
                CapitalAmount = 1000m,
                TermInMonths = 1,
                AnnualInterestRate = 10m,
                Status = LoanStatus.Active,
                CreatedByUserId = "admin-1",
                CreatedAt = Now.AddMonths(-1),
                Installments =
                [
                    Installment(1, Now.AddMonths(-1), InstallmentPaymentStatus.Paid, pending: 0m)
                ]
            };

            harness.Loans
                .Setup(repository => repository.GetWithInstallmentsAsync(
                    30,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(loan);

            Func<Task> action = () => harness.Sut.UpdateRateAsync(
                30,
                new UpdateLoanRateDto { AnnualInterestRate = 12m });

            await action.Should().ThrowAsync<BusinessException>()
                .WithMessage(LoanMessages.NoFutureInstallments);
        }

        [Fact]
        public async Task UpdateRateAsync_WhenLoanDoesNotExist_Throws()
        {
            Harness harness = new();
            harness.Loans
                .Setup(repository => repository.GetWithInstallmentsAsync(
                    99,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((Loan?)null);

            Func<Task> action = () => harness.Sut.UpdateRateAsync(
                99,
                new UpdateLoanRateDto { AnnualInterestRate = 12m });

            await action.Should().ThrowAsync<BusinessException>()
                .WithMessage(LoanMessages.LoanNotFound);
        }
    }
}
