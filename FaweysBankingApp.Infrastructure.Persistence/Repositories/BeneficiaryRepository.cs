using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Persistence.Repositories
{
    public sealed class BeneficiaryRepository
        : GenericRepository<Beneficiary>, IBeneficiaryRepository
    {
        public BeneficiaryRepository(FaweysBankingAppContext context) : base(context)
        {
        }

        public async Task<IReadOnlyList<Beneficiary>> GetByClientIdWithAccountAsync(
            string clientId,
            bool onlyActiveAccounts = true,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(clientId);

            IQueryable<Beneficiary> query = DbSet
                .AsNoTracking()
                .Include(beneficiary => beneficiary.BeneficiaryAccount)
                .Where(beneficiary => beneficiary.ClientId == clientId);

            if (onlyActiveAccounts)
            {
                query = query.Where(beneficiary =>
                    beneficiary.BeneficiaryAccount!.Status == AccountStatus.Active);
            }

            return await query
                .OrderByDescending(beneficiary => beneficiary.CreatedAt)
                .ThenByDescending(beneficiary => beneficiary.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<Beneficiary?> GetByIdAndClientIdAsync(
            int id,
            string clientId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(clientId);

            return await DbSet
                .Include(beneficiary => beneficiary.BeneficiaryAccount)
                .FirstOrDefaultAsync(
                    beneficiary => beneficiary.Id == id && beneficiary.ClientId == clientId,
                    cancellationToken);
        }

        public async Task<bool> ExistsForClientAndAccountAsync(
            string clientId,
            int savingsAccountId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(clientId);

            return await DbSet
                .AsNoTracking()
                .AnyAsync(
                    beneficiary => beneficiary.ClientId == clientId &&
                                   beneficiary.BeneficiaryAccountId == savingsAccountId,
                    cancellationToken);
        }
    }
}