using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Domain.Interfaces
{
    public interface ILoanRepository : IGenericRepository<Loan>
    {
        Task<PagedResult<Loan>> GetPagedAsync(
            int page,
            int pageSize,
            string? clientId,
            LoanStatus? status,
            bool activeFirst,
            CancellationToken cancellationToken = default);

        Task<Loan?> GetWithInstallmentsAsync(
            int loanId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<LoanInstallment>> GetInstallmentsByLoanIdsAsync(
            IEnumerable<int> loanIds,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<LoanInstallment>> GetInstallmentsForOverdueEvaluationAsync(
            DateTime referenceDate,
            CancellationToken cancellationToken = default);

        Task<bool> ClientHasActiveLoanAsync(
            string clientId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<string>> GetClientIdsWithActiveLoanAsync(
            CancellationToken cancellationToken = default);
    }
}
