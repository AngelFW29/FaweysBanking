using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;

namespace FaweysBankingApp.Core.Application.Services
{
    public sealed class ClientDebtService : IClientDebtService
    {
        private const int BatchSize = 1000;

        private readonly IGenericRepository<Loan> _loans;
        private readonly IGenericRepository<LoanInstallment> _loanInstallments;
        private readonly IGenericRepository<CreditCard> _creditCards;
        private readonly IUserQueryService _userQueryService;

        public ClientDebtService(
            IGenericRepository<Loan> loans,
            IGenericRepository<LoanInstallment> loanInstallments,
            IGenericRepository<CreditCard> creditCards,
            IUserQueryService userQueryService)
        {
            _loans = loans ?? throw new ArgumentNullException(nameof(loans));
            _loanInstallments = loanInstallments ?? throw new ArgumentNullException(nameof(loanInstallments));
            _creditCards = creditCards ?? throw new ArgumentNullException(nameof(creditCards));
            _userQueryService = userQueryService ?? throw new ArgumentNullException(nameof(userQueryService));
        }

        public async Task<IReadOnlyDictionary<string, decimal>> GetTotalDebtByClientIdsAsync(
            IEnumerable<string> clientIds,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(clientIds);

            List<string> ids = clientIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            Dictionary<string, decimal> totals = ids
                .ToDictionary(id => id, _ => 0m, StringComparer.Ordinal);

            foreach (List<string> batch in Batch(ids))
            {
                await AccumulateLoanDebtAsync(batch, totals, cancellationToken);
                await AccumulateCardDebtAsync(batch, totals, cancellationToken);
            }

            foreach (string id in totals.Keys.ToList())
            {
                totals[id] = Round(totals[id]);
            }

            return totals;
        }

        public async Task<decimal> GetTotalDebtByClientIdAsync(
            string clientId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                return 0m;
            }

            string normalized = clientId.Trim();

            IReadOnlyDictionary<string, decimal> debts =
                await GetTotalDebtByClientIdsAsync([normalized], cancellationToken);

            return debts.TryGetValue(normalized, out decimal total) ? total : 0m;
        }

        public async Task<decimal> GetAverageDebtOfActiveClientsAsync(
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<ClientSummaryDto> activeClients =
                await _userQueryService.GetActiveClientsAsync(null, cancellationToken);

            if (activeClients.Count == 0)
            {
                return 0m;
            }

            IReadOnlyDictionary<string, decimal> debts =
                await GetTotalDebtByClientIdsAsync(
                    activeClients.Select(client => client.ClientId),
                    cancellationToken);

            decimal total = debts.Values.Sum();

            return Round(total / activeClients.Count);
        }

        private async Task AccumulateLoanDebtAsync(
            List<string> clientIds,
            Dictionary<string, decimal> totals,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<Loan> loans = await _loans.FindAsync(
                loan => clientIds.Contains(loan.ClientId) && loan.Status == LoanStatus.Active,
                cancellationToken);

            if (loans.Count == 0)
            {
                return;
            }

            List<int> loanIds = loans.Select(loan => loan.Id).ToList();

            IReadOnlyList<LoanInstallment> installments = await _loanInstallments.FindAsync(
                installment => loanIds.Contains(installment.LoanId) &&
                               installment.PaymentStatus != InstallmentPaymentStatus.Paid,
                cancellationToken);

            ILookup<int, LoanInstallment> installmentsByLoan =
                installments.ToLookup(installment => installment.LoanId);

            foreach (Loan loan in loans)
            {
                decimal pending = installmentsByLoan[loan.Id]
                    .Sum(installment => installment.PendingAmount);

                if (totals.ContainsKey(loan.ClientId))
                {
                    totals[loan.ClientId] += pending;
                }
            }
        }

        private async Task AccumulateCardDebtAsync(
            List<string> clientIds,
            Dictionary<string, decimal> totals,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<CreditCard> cards = await _creditCards.FindAsync(
                card => clientIds.Contains(card.ClientId) && card.Status == CardStatus.Active,
                cancellationToken);

            foreach (CreditCard card in cards)
            {
                if (totals.ContainsKey(card.ClientId))
                {
                    totals[card.ClientId] += card.CurrentDebt;
                }
            }
        }

        private static IEnumerable<List<string>> Batch(List<string> ids)
        {
            for (int index = 0; index < ids.Count; index += BatchSize)
            {
                yield return ids.GetRange(index, Math.Min(BatchSize, ids.Count - index));
            }
        }

        private static decimal Round(decimal value)
            => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
