using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Persistence.Repositories
{
    public sealed class LoanRepository
        : GenericRepository<Loan>, ILoanRepository
    {
        public LoanRepository(FaweysBankingAppContext context) : base(context)
        {
        }

        public async Task<PagedResult<Loan>> GetPagedAsync(
            int page,
            int pageSize,
            string? clientId,
            LoanStatus? status,
            bool activeFirst,
            CancellationToken cancellationToken = default)
        {
            IQueryable<Loan> query = DbSet.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(clientId))
            {
                query = query.Where(loan => loan.ClientId == clientId);
            }

            if (status.HasValue)
            {
                query = query.Where(loan => loan.Status == status.Value);
            }

            int totalRecords = await query.CountAsync(cancellationToken);

            query = activeFirst
                ? query
                    .OrderByDescending(loan => loan.Status == LoanStatus.Active)
                    .ThenByDescending(loan => loan.CreatedAt)
                    .ThenByDescending(loan => loan.Id)
                : query
                    .OrderByDescending(loan => loan.CreatedAt)
                    .ThenByDescending(loan => loan.Id);

            List<Loan> data = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<Loan>
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                Data = data
            };
        }

        public Task<Loan?> GetWithInstallmentsAsync(
            int loanId,
            CancellationToken cancellationToken = default)
            => DbSet.AsNoTracking()
                .Include(loan => loan.Installments)
                .FirstOrDefaultAsync(loan => loan.Id == loanId, cancellationToken);

        public async Task<IReadOnlyList<LoanInstallment>> GetInstallmentsByLoanIdsAsync(
            IEnumerable<int> loanIds,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(loanIds);

            List<int> ids = loanIds.Distinct().ToList();

            if (ids.Count == 0)
            {
                return [];
            }

            return await Context.LoanInstallments
                .AsNoTracking()
                .Where(installment => ids.Contains(installment.LoanId))
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<LoanInstallment>> GetInstallmentsForOverdueEvaluationAsync(
            DateTime referenceDate,
            CancellationToken cancellationToken = default)
        {
            DateTime today = referenceDate.Date;

            return await Context.LoanInstallments
                .Include(installment => installment.Loan)
                .Where(installment =>
                    installment.IsLate ||
                    (installment.PaymentStatus != InstallmentPaymentStatus.Paid &&
                     installment.DueDate.Date < today))
                .ToListAsync(cancellationToken);
        }

        public Task<bool> ClientHasActiveLoanAsync(
            string clientId,
            CancellationToken cancellationToken = default)
            => DbSet.AsNoTracking().AnyAsync(
                loan => loan.ClientId == clientId && loan.Status == LoanStatus.Active,
                cancellationToken);

        public async Task<IReadOnlyList<string>> GetClientIdsWithActiveLoanAsync(
            CancellationToken cancellationToken = default)
            => await DbSet.AsNoTracking()
                .Where(loan => loan.Status == LoanStatus.Active)
                .Select(loan => loan.ClientId)
                .Distinct()
                .ToListAsync(cancellationToken);
    }
}
