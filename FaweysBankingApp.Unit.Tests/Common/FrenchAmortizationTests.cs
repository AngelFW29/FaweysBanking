using FaweysBankingApp.Core.Application.Common.Loans;
using FluentAssertions;

namespace FaweysBankingApp.Unit.Tests.Common
{
    public sealed class FrenchAmortizationTests
    {
        private static readonly DateTime CreatedAt =
            new(2025, 7, 5, 10, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void BuildSchedule_ZeroRate_DividesCapitalEqually()
        {
            IReadOnlyList<LoanScheduleItem> schedule =
                FrenchAmortization.BuildSchedule(1200m, 0m, 12, CreatedAt);

            schedule.Should().HaveCount(12);
            schedule.Should().OnlyContain(item => item.InterestAmount == 0m);
            schedule.Sum(item => item.InstallmentAmount).Should().Be(1200m);
            schedule.Sum(item => item.CapitalAmount).Should().Be(1200m);
            schedule[0].InstallmentAmount.Should().Be(100m);
        }

        [Fact]
        public void BuildSchedule_FrenchSystem_CalculatesFixedPayment()
        {
            IReadOnlyList<LoanScheduleItem> schedule =
                FrenchAmortization.BuildSchedule(100000m, 12m, 12, CreatedAt);

            schedule.Should().HaveCount(12);
            schedule[0].InstallmentAmount.Should().Be(8884.88m);
            schedule[0].InterestAmount.Should().Be(1000m);
            schedule[0].CapitalAmount.Should().Be(7884.88m);
        }

        [Fact]
        public void BuildSchedule_LastInstallment_ClosesPendingCapital()
        {
            IReadOnlyList<LoanScheduleItem> schedule =
                FrenchAmortization.BuildSchedule(100000m, 12m, 12, CreatedAt);

            schedule.Sum(item => item.CapitalAmount).Should().Be(100000m);
            schedule[^1].CapitalAmount.Should().Be(8796.88m);
        }

        [Fact]
        public void BuildSchedule_FirstDueDate_IsNextMonthSameDay()
        {
            IReadOnlyList<LoanScheduleItem> schedule =
                FrenchAmortization.BuildSchedule(600m, 6m, 6, CreatedAt);

            schedule[0].DueDate.Should().Be(new DateTime(2025, 8, 5, 10, 0, 0));
            schedule[5].DueDate.Should().Be(new DateTime(2026, 1, 5, 10, 0, 0));
        }

        [Fact]
        public void BuildSchedule_StoresPendingEqualtoAmount()
        {
            IReadOnlyList<LoanScheduleItem> schedule =
                FrenchAmortization.BuildSchedule(60000m, 24m, 24, CreatedAt);

            schedule.Should().OnlyContain(item =>
                item.PendingAmount == item.InstallmentAmount);
        }

        [Fact]
        public void RecalculateFuture_KeepsNumbersAndDates()
        {
            IReadOnlyList<LoanScheduleItem> schedule =
                FrenchAmortization.BuildSchedule(120000m, 12m, 12, CreatedAt);

            IReadOnlyList<LoanScheduleItem> future = schedule.Skip(6).ToList();
            IReadOnlyList<LoanScheduleItem> recalculated =
                FrenchAmortization.RecalculateFuture(future, 0m);

            recalculated.Select(item => item.InstallmentNumber)
                .Should().Equal(future.Select(item => item.InstallmentNumber));
            recalculated.Select(item => item.DueDate)
                .Should().Equal(future.Select(item => item.DueDate));
            recalculated.Sum(item => item.CapitalAmount)
                .Should().Be(future.Sum(item => item.CapitalAmount));
            recalculated.Should().OnlyContain(item => item.InterestAmount == 0m);
        }

        [Fact]
        public void RecalculateFuture_UsesOnlyRemainingCapital()
        {
            IReadOnlyList<LoanScheduleItem> schedule =
                FrenchAmortization.BuildSchedule(100000m, 12m, 12, CreatedAt);

            IReadOnlyList<LoanScheduleItem> future = schedule.Skip(9).ToList();
            decimal remainingCapital = future.Sum(item => item.CapitalAmount);

            IReadOnlyList<LoanScheduleItem> recalculated =
                FrenchAmortization.RecalculateFuture(future, 12m);

            recalculated.Should().HaveCount(3);
            recalculated.Sum(item => item.CapitalAmount)
                .Should().Be(remainingCapital);
        }
    }
}
