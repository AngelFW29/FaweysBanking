using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Persistence.Seeds
{
    public static class DefaultSavingsAccounts
    {
        public static async Task SeedAsync(
            FaweysBankingAppContext context, string adminId, string clientId, string commerceUserId)
        {
            await SeedPrimaryAccountAsync(context, clientId, "100000001", 10000m, adminId);
            await SeedPrimaryAccountAsync(context, commerceUserId, "100000002", 0m, adminId);
        }
        private static async Task SeedPrimaryAccountAsync(FaweysBankingAppContext context, 
            string ownerId, string accountNumber, decimal balance, string adminId)
        {
            if (await context.Set<SavingsAccount>()
                    .AnyAsync(x => x.ClientId == ownerId && x.Type == AccountType.Primary))
            {
                return;
            }

            var account = new SavingsAccount
            {
                AccountNumber = accountNumber,
                Balance = balance,
                Type = AccountType.Primary,
                Status = AccountStatus.Active,
                ClientId = ownerId,
                CreatedByUserId = adminId
            };

            if (balance > 0)
            {
                account.Transactions.Add(new Transaction
                {
                    Amount = balance,
                    Type = TransactionType.Credit,
                    Status = TransactionStatus.Approved,
                    Operation = OperationType.InitialBalance,
                    Origin = "APERTURA",
                    Beneficiary = accountNumber
                });
            }

            context.Set<SavingsAccount>().Add(account);
            await context.SaveChangesAsync();
        }
    }
}