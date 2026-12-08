namespace FaweysBankingApp.Core.Application.Common.Loans
{
    public sealed record LoanScheduleItem(
        int InstallmentNumber,
        DateTime DueDate,
        decimal InstallmentAmount,
        decimal InterestAmount,
        decimal CapitalAmount,
        decimal PendingAmount);

    public static class FrenchAmortization
    {
        public static IReadOnlyList<LoanScheduleItem> BuildSchedule(
            decimal principal,
            decimal annualInterestRate,
            int termInMonths,
            DateTime createdAt)
        {
            if (principal <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(principal));
            }

            if (termInMonths <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(termInMonths));
            }

            if (annualInterestRate < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(annualInterestRate));
            }

            decimal monthlyRate = MonthlyRate(annualInterestRate);
            decimal payment = CalculatePayment(principal, monthlyRate, termInMonths);
            decimal balance = Round(principal);

            List<LoanScheduleItem> schedule = new(termInMonths);

            for (int number = 1; number <= termInMonths; number++)
            {
                decimal interest = Round(balance * monthlyRate);
                decimal capital = number == termInMonths
                    ? balance
                    : Round(payment - interest);

                if (capital > balance)
                {
                    capital = balance;
                }

                if (capital < 0m)
                {
                    capital = 0m;
                }

                decimal amount = Round(capital + interest);

                schedule.Add(new LoanScheduleItem(
                    number,
                    createdAt.AddMonths(number),
                    amount,
                    interest,
                    capital,
                    amount));

                balance = Round(balance - capital);
            }

            return schedule;
        }

        public static IReadOnlyList<LoanScheduleItem> RecalculateFuture(
            IReadOnlyList<LoanScheduleItem> futureInstallments,
            decimal annualInterestRate)
        {
            ArgumentNullException.ThrowIfNull(futureInstallments);

            if (futureInstallments.Count == 0)
            {
                return [];
            }

            if (annualInterestRate < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(annualInterestRate));
            }

            decimal principal = Round(futureInstallments.Sum(item => item.CapitalAmount));

            if (principal <= 0m)
            {
                return futureInstallments;
            }

            decimal monthlyRate = MonthlyRate(annualInterestRate);
            decimal payment = CalculatePayment(principal, monthlyRate, futureInstallments.Count);
            decimal balance = principal;

            List<LoanScheduleItem> schedule = new(futureInstallments.Count);

            for (int index = 0; index < futureInstallments.Count; index++)
            {
                LoanScheduleItem current = futureInstallments[index];
                bool isLast = index == futureInstallments.Count - 1;

                decimal interest = Round(balance * monthlyRate);
                decimal capital = isLast ? balance : Round(payment - interest);

                if (capital > balance)
                {
                    capital = balance;
                }

                if (capital < 0m)
                {
                    capital = 0m;
                }

                decimal amount = Round(capital + interest);

                schedule.Add(new LoanScheduleItem(
                    current.InstallmentNumber,
                    current.DueDate,
                    amount,
                    interest,
                    capital,
                    amount));

                balance = Round(balance - capital);
            }

            return schedule;
        }

        public static decimal CalculateMonthlyPayment(
            decimal principal,
            decimal annualInterestRate,
            int termInMonths)
        {
            if (principal <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(principal));
            }

            if (termInMonths <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(termInMonths));
            }

            if (annualInterestRate < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(annualInterestRate));
            }

            return CalculatePayment(
                principal,
                MonthlyRate(annualInterestRate),
                termInMonths);
        }

        public static decimal Round(decimal value)
            => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

        private static decimal MonthlyRate(decimal annualInterestRate)
            => annualInterestRate / 100m / 12m;

        private static decimal CalculatePayment(
            decimal principal,
            decimal monthlyRate,
            int termInMonths)
        {
            if (monthlyRate == 0m)
            {
                return Round(principal / termInMonths);
            }

            double rate = (double)monthlyRate;
            decimal factor = (decimal)Math.Pow(1d + rate, termInMonths);

            return Round(principal * monthlyRate * factor / (factor - 1m));
        }
    }
}
