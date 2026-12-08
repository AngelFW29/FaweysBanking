using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.Loans;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.Loans.Commands.CreateLoan;
using FaweysBankingApp.Core.Application.Features.Loans.Commands.UpdateLoanRate;
using FaweysBankingApp.Core.Application.Features.Loans.Queries.GetLoanDetail;
using FaweysBankingApp.Core.Application.Features.Loans.Queries.GetLoans;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Moq;
using System.Linq.Expressions;

namespace FaweysBankingApp.Unit.Tests.Features
{
    public sealed class LoanApiHandlersTests
    {
        private readonly Mock<ILoanService> _loanService = new();
        private readonly Mock<ILoanRepository> _loans = new();
        private readonly Mock<IUserQueryService> _users = new();

        private static ClientSummaryDto Client(string id = "client-1") =>
            new()
            {
                ClientId = id,
                IdCard = "001-0000000-1",
                FirstName = "Ana",
                LastName = "Pérez",
                Email = "ana@example.com",
                IsActive = true
            };

        private static LoanDto Loan(bool isLate = false) =>
            new()
            {
                Id = 10,
                LoanNumber = "987654321",
                ClientId = "client-1",
                ClientFullName = "Ana Pérez",
                CapitalAmount = 100000m,
                TermInMonths = 12,
                AnnualInterestRate = 12m,
                Status = LoanStatus.Active,
                TotalInstallments = 12,
                PaidInstallments = 3,
                PendingAmount = 76250m,
                MonthlyInstallment = 8884.88m,
                TotalAmountToPay = 106618.56m,
                ClientIsLate = isLate,
                CreatedAt = new DateTime(2026, 7, 1, 10, 30, 0, DateTimeKind.Utc)
            };

        private static LoanDetailDto LoanDetail() =>
            new()
            {
                Loan = Loan(),
                Installments =
                [
                    new LoanInstallmentDto
                    {
                        Id = 1,
                        InstallmentNumber = 1,
                        DueDate = new DateTime(2026, 8, 1),
                        InstallmentAmount = 8884.88m,
                        InterestAmount = 1000m,
                        CapitalAmount = 7884.88m,
                        PendingAmount = 0m,
                        PaymentStatus = InstallmentPaymentStatus.Paid,
                        IsLate = false
                    },
                    new LoanInstallmentDto
                    {
                        Id = 2,
                        InstallmentNumber = 2,
                        DueDate = new DateTime(2026, 9, 1),
                        InstallmentAmount = 8884.88m,
                        InterestAmount = 921.15m,
                        CapitalAmount = 7963.73m,
                        PendingAmount = 8884.88m,
                        PaymentStatus = InstallmentPaymentStatus.Pending,
                        IsLate = false
                    }
                ]
            };

        private static LoanRiskAssessmentDto Risk(
            bool requiresConfirmation,
            decimal currentDebt,
            decimal projectedDebt,
            decimal averageDebt) =>
            new()
            {
                CurrentDebt = currentDebt,
                ProjectedDebt = projectedDebt,
                AverageDebt = averageDebt,
                RequiresConfirmation = requiresConfirmation,
                WarningMessage = requiresConfirmation
                    ? "Asignar este préstamo convertirá al cliente en un cliente de alto riesgo."
                    : null
            };

        // ---------------- Validadores ----------------

        [Fact]
        public void GetLoansQueryValidator_RejectsInvalidPaginationAndStatus()
        {
            var validator = new GetLoansQueryValidator();

            validator.Validate(new GetLoansQuery(0, 20, null, null))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetLoansQuery(1, 21, null, null))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetLoansQuery(1, 20, "otro", null))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetLoansQuery(1, 20, "todos", null))
                .IsValid.Should().BeTrue();
        }

        [Fact]
        public void CreateLoanCommandValidator_RequiresFieldsAndAllowedTerm()
        {
            var validator = new CreateLoanCommandValidator();

            validator.Validate(new CreateLoanCommand(null, 1000m, 12, 10m))
                .IsValid.Should().BeFalse();
            validator.Validate(new CreateLoanCommand("client-1", null, 12, 10m))
                .IsValid.Should().BeFalse();
            validator.Validate(new CreateLoanCommand("client-1", 0m, 12, 10m))
                .IsValid.Should().BeFalse();
            validator.Validate(new CreateLoanCommand("client-1", 1000m, null, 10m))
                .IsValid.Should().BeFalse();
            validator.Validate(new CreateLoanCommand("client-1", 1000m, 7, 10m))
                .IsValid.Should().BeFalse();
            validator.Validate(new CreateLoanCommand("client-1", 1000m, 12, null))
                .IsValid.Should().BeFalse();
            validator.Validate(new CreateLoanCommand("client-1", 1000m, 12, -1m))
                .IsValid.Should().BeFalse();
            validator.Validate(new CreateLoanCommand("client-1", 1000m, 12, 10m))
                .IsValid.Should().BeTrue();
        }

        [Fact]
        public void UpdateLoanRateCommandValidator_RequiresIdAndNonNegativeRate()
        {
            var validator = new UpdateLoanRateCommandValidator();

            validator.Validate(new UpdateLoanRateCommand(0, 10m))
                .IsValid.Should().BeFalse();
            validator.Validate(new UpdateLoanRateCommand(1, null))
                .IsValid.Should().BeFalse();
            validator.Validate(new UpdateLoanRateCommand(1, -1m))
                .IsValid.Should().BeFalse();
            validator.Validate(new UpdateLoanRateCommand(1, 10.5m))
                .IsValid.Should().BeTrue();
        }

        // ---------------- Handlers ----------------

        [Fact]
        public async Task GetLoans_UnknownIdentification_ReturnsEmptyPage()
        {
            _users
                .Setup(users => users.GetClientByIdCardAsync("000", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClientSummaryDto?)null);

            var handler = new GetLoansQueryHandler(
                _loanService.Object,
                _loans.Object,
                _users.Object);

            PagedResult<LoanResponseDto> result = await handler.Handle(
                new GetLoansQuery(1, 20, null, "000"),
                CancellationToken.None);

            result.TotalRecords.Should().Be(0);
            result.Data.Should().BeEmpty();
            _loanService.Verify(
                service => service.GetPagedAsync(
                    It.IsAny<LoanFilterDto>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetLoans_ValidQuery_MapsSpanishStatusAndPaymentStatus()
        {
            _loanService
                .Setup(service => service.GetPagedAsync(
                    It.IsAny<LoanFilterDto>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<LoanDto>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 1,
                    Data = [Loan(isLate: true)]
                });

            var handler = new GetLoansQueryHandler(
                _loanService.Object,
                _loans.Object,
                _users.Object);

            PagedResult<LoanResponseDto> result = await handler.Handle(
                new GetLoansQuery(1, 20, "activos", null),
                CancellationToken.None);

            result.TotalRecords.Should().Be(1);
            result.Data.Single().Status.Should().Be("Activo");
            result.Data.Single().ClientPaymentStatus.Should().Be("En mora");
            result.Data.Single().MonthlyInstallment.Should().Be(8884.88m);
        }

        [Fact]
        public async Task CreateLoan_UnknownClient_ThrowsNotFound()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("missing", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClientSummaryDto?)null);

            var handler = new CreateLoanCommandHandler(
                _loanService.Object,
                _users.Object);

            Func<Task> act = () => handler.Handle(
                new CreateLoanCommand("missing", 1000m, 12, 10m),
                CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task CreateLoan_ProjectedHighRiskWithoutConfirmation_ThrowsConflictWithRiskData()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("client-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(Client());

            _loanService
                .Setup(service => service.EvaluateRiskAsync(
                    It.IsAny<SaveLoanDto>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Risk(true, 25000m, 132500m, 80000m));

            var handler = new CreateLoanCommandHandler(
                _loanService.Object,
                _users.Object);

            Func<Task> act = () => handler.Handle(
                new CreateLoanCommand("client-1", 100000m, 12, 12m),
                CancellationToken.None);

            HighRiskConflictException exception =
                (await act.Should().ThrowAsync<HighRiskConflictException>()).Which;

            exception.RiskType.Should().Be("ProjectedHighRisk");
            exception.CurrentDebt.Should().Be(25000m);
            exception.ProjectedDebt.Should().Be(132500m);
            exception.AverageDebt.Should().Be(80000m);

            _loanService.Verify(
                service => service.CreateAsync(
                    It.IsAny<SaveLoanDto>(),
                    It.IsAny<bool>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateLoan_CurrentHighRiskWithoutConfirmation_UsesCurrentRiskType()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("client-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(Client());

            _loanService
                .Setup(service => service.EvaluateRiskAsync(
                    It.IsAny<SaveLoanDto>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Risk(true, 90000m, 100000m, 80000m));

            var handler = new CreateLoanCommandHandler(
                _loanService.Object,
                _users.Object);

            Func<Task> act = () => handler.Handle(
                new CreateLoanCommand("client-1", 10000m, 12, 12m),
                CancellationToken.None);

            HighRiskConflictException exception =
                (await act.Should().ThrowAsync<HighRiskConflictException>()).Which;

            exception.RiskType.Should().Be("CurrentHighRisk");
        }

        [Fact]
        public async Task CreateLoan_HighRiskWithConfirmation_CreatesLoan()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("client-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(Client());

            _loanService
                .Setup(service => service.CreateAsync(
                    It.IsAny<SaveLoanDto>(),
                    true,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LoanOperationResultDto { Loan = Loan() });

            var handler = new CreateLoanCommandHandler(
                _loanService.Object,
                _users.Object);

            LoanResponseDto result = await handler.Handle(
                new CreateLoanCommand("client-1", 100000m, 12, 12m, ConfirmHighRisk: true),
                CancellationToken.None);

            result.LoanNumber.Should().Be("987654321");
            result.Status.Should().Be("Activo");

            _loanService.Verify(
                service => service.EvaluateRiskAsync(
                    It.IsAny<SaveLoanDto>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateLoan_WithoutRisk_CreatesLoan()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("client-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(Client());

            _loanService
                .Setup(service => service.EvaluateRiskAsync(
                    It.IsAny<SaveLoanDto>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Risk(false, 0m, 10000m, 80000m));

            _loanService
                .Setup(service => service.CreateAsync(
                    It.IsAny<SaveLoanDto>(),
                    false,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LoanOperationResultDto { Loan = Loan() });

            var handler = new CreateLoanCommandHandler(
                _loanService.Object,
                _users.Object);

            LoanResponseDto result = await handler.Handle(
                new CreateLoanCommand("client-1", 100000m, 12, 12m),
                CancellationToken.None);

            result.Id.Should().Be(10);
        }

        [Fact]
        public async Task GetLoanDetail_UnknownLoan_ThrowsNotFound()
        {
            _loans
                .Setup(repo => repo.ExistsAsync(
                    It.IsAny<Expression<Func<Loan, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var handler = new GetLoanDetailQueryHandler(
                _loanService.Object,
                _loans.Object);

            Func<Task> act = () => handler.Handle(
                new GetLoanDetailQuery(99),
                CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task GetLoanDetail_ValidLoan_ReturnsAmortization()
        {
            _loans
                .Setup(repo => repo.ExistsAsync(
                    It.IsAny<Expression<Func<Loan, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _loanService
                .Setup(service => service.GetDetailAsync(10, It.IsAny<CancellationToken>()))
                .ReturnsAsync(LoanDetail());

            var handler = new GetLoanDetailQueryHandler(
                _loanService.Object,
                _loans.Object);

            LoanDetailResponseDto result = await handler.Handle(
                new GetLoanDetailQuery(10),
                CancellationToken.None);

            result.LoanNumber.Should().Be("987654321");
            result.Amortization.Should().HaveCount(2);
            result.Amortization[0].PaymentStatus.Should().Be("Pagada");
            result.Amortization[1].PaymentStatus.Should().Be("Pendiente");
        }

        [Fact]
        public async Task UpdateLoanRate_UnknownLoan_ThrowsNotFound()
        {
            _loans
                .Setup(repo => repo.ExistsAsync(
                    It.IsAny<Expression<Func<Loan, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var handler = new UpdateLoanRateCommandHandler(
                _loanService.Object,
                _loans.Object);

            Func<Task> act = () => handler.Handle(
                new UpdateLoanRateCommand(99, 10m),
                CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task UpdateLoanRate_ValidLoan_CallsService()
        {
            _loans
                .Setup(repo => repo.ExistsAsync(
                    It.IsAny<Expression<Func<Loan, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _loanService
                .Setup(service => service.UpdateRateAsync(
                    10,
                    It.IsAny<UpdateLoanRateDto>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LoanOperationResultDto { Loan = Loan() });

            var handler = new UpdateLoanRateCommandHandler(
                _loanService.Object,
                _loans.Object);

            await handler.Handle(
                new UpdateLoanRateCommand(10, 10.5m),
                CancellationToken.None);

            _loanService.Verify(
                service => service.UpdateRateAsync(
                    10,
                    It.Is<UpdateLoanRateDto>(dto => dto.AnnualInterestRate == 10.5m),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}
