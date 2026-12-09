using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using FaweysBankingApp.Integration.Tests.Common;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Integration.Tests.Persistence.Repositories;

public sealed class LoanRepositorySqliteTests : IDisposable
{
    private readonly SqliteInMemoryDbFactory _factory;
    private readonly LoanRepository _repository;

    public LoanRepositorySqliteTests()
    {
        _factory = new SqliteInMemoryDbFactory();
        _repository = new LoanRepository(_factory.Context);
    }

    public void Dispose() => _factory.Dispose();

    private static Loan NewLoan(string number, string clientId) => new()
    {
        LoanNumber = number,
        ClientId = clientId,
        CapitalAmount = 1200m,
        TermInMonths = 3,
        AnnualInterestRate = 12m,
        Status = LoanStatus.Active,
        CreatedByUserId = "admin",
        CreatedAt = DateTime.UtcNow
    };

    private static LoanInstallment NewInstallment(int loanId, int number, decimal amount,
        InstallmentPaymentStatus status = InstallmentPaymentStatus.Pending) => new()
        {
            LoanId = loanId,
            InstallmentNumber = number,
            DueDate = DateTime.UtcNow.AddMonths(number),
            InstallmentAmount = amount,
            InterestAmount = amount * 0.1m,
            CapitalAmount = amount * 0.9m,
            PendingAmount = status == InstallmentPaymentStatus.Paid ? 0m : amount,
            PaymentStatus = status,
            IsLate = false
        };

    [Fact]
    public async Task CreateLoanWithInstallments_PersistsAndLoadsNavigation()
    {
        var loan = NewLoan("200000001", "c1");
        loan.Installments.Add(NewInstallment(0, 1, 400m));
        loan.Installments.Add(NewInstallment(0, 2, 400m));
        loan.Installments.Add(NewInstallment(0, 3, 400m));
        await _factory.Context.Loans.AddAsync(loan);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await _repository.GetWithInstallmentsAsync(loan.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Installments.Should().HaveCount(3);
        reloaded.Installments.Sum(i => i.PendingAmount).Should().Be(1200m);
    }

    [Fact]
    public async Task Installment_WithInvalidLoanId_ViolatesForeignKey()
    {
        _factory.Context.LoanInstallments.Add(NewInstallment(loanId: 999, number: 1, amount: 100m));

        Func<Task> act = () => _factory.Context.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public void DeleteLoanWithInstallments_BlockedByRequiredForeignKey()
    {
        // Arrange
        var loan = NewLoan("200000001", "c1");
        loan.Installments.Add(NewInstallment(0, 1, 400m));
        _factory.Context.Loans.Add(loan);
        _factory.Context.SaveChanges();
        _factory.Context.ChangeTracker.Clear();

        var tracked = _factory.Context.Loans.Include(l => l.Installments).First();

        // Act & Assert: EF bloquea a nivel de ChangeTracker
        Action act = () => _factory.Context.Loans.Remove(tracked);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*severed*");
    }

    [Fact]
    public async Task GetInstallmentsForOverdueEvaluation_Sqlite_FiltersUnpaidOverdueAndFlagged()
    {
        var reference = new DateTime(2026, 3, 15);
        var loan = NewLoan("200000001", "c1");
        await _factory.Context.Loans.AddAsync(loan);
        await _factory.Context.SaveChangesAsync();

        _factory.Context.LoanInstallments.AddRange(
            new LoanInstallment { LoanId = loan.Id, InstallmentNumber = 1, DueDate = new DateTime(2026, 3, 1), InstallmentAmount = 400m, PendingAmount = 400m, PaymentStatus = InstallmentPaymentStatus.Pending, IsLate = false },
            new LoanInstallment { LoanId = loan.Id, InstallmentNumber = 2, DueDate = new DateTime(2026, 4, 1), InstallmentAmount = 400m, PendingAmount = 400m, PaymentStatus = InstallmentPaymentStatus.Pending, IsLate = false },
            new LoanInstallment { LoanId = loan.Id, InstallmentNumber = 3, DueDate = new DateTime(2026, 3, 1), InstallmentAmount = 400m, PendingAmount = 0m, PaymentStatus = InstallmentPaymentStatus.Paid, IsLate = false });
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var result = await _repository.GetInstallmentsForOverdueEvaluationAsync(reference);

        result.Should().ContainSingle(i => i.InstallmentNumber == 1);
        result.Should().OnlyContain(i => i.Loan != null);
    }

    [Fact]
    public async Task UpdateInstallmentPaymentStatus_PersistsToRealDb()
    {
        // Arrange
        var loan = NewLoan("200000001", "c1");
        loan.Installments.Add(NewInstallment(0, 1, 400m));
        await _factory.Context.Loans.AddAsync(loan);
        await _factory.Context.SaveChangesAsync();

        int installmentId = loan.Installments.First().Id;
        _factory.Context.ChangeTracker.Clear();

        // Act: trackear directamente desde el context, no desde el repo AsNoTracking
        var tracked = await _factory.Context.LoanInstallments
            .FirstAsync(i => i.Id == installmentId);
        tracked.PaymentStatus = InstallmentPaymentStatus.PartiallyPaid;
        tracked.PendingAmount = 200m;
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        // Assert
        var reloaded = await _factory.Context.LoanInstallments.AsNoTracking()
            .SingleAsync(i => i.Id == installmentId);
        reloaded.PaymentStatus.Should().Be(InstallmentPaymentStatus.PartiallyPaid);
        reloaded.PendingAmount.Should().Be(200m);
    }
}