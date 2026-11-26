using FaweysBankingApp.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaweysBankingApp.Infrastructure.Persistence.EntityConfigurations
{
    public class SavingsAccountConfiguration : IEntityTypeConfiguration<SavingsAccount>
    {
        public void Configure(EntityTypeBuilder<SavingsAccount> builder)
        {
            #region Basic configuration
            builder.ToTable("SavingsAccounts");
            builder.HasKey(sa => sa.Id);
            #endregion

            #region Property & Index configurations
            builder.Property(sa => sa.AccountNumber).IsRequired().HasMaxLength(9);
            builder.Property(sa => sa.Balance).HasPrecision(18, 2);
            builder.Property(sa => sa.ClientId).IsRequired().HasMaxLength(450);
            builder.Property(sa => sa.CreatedByUserId).HasMaxLength(450);

            builder.HasIndex(sa => sa.AccountNumber).IsUnique();
            builder.HasIndex(sa => sa.ClientId);
            #endregion

            #region Relationships
            builder.HasMany(sa => sa.Transactions)
               .WithOne(t => t.SavingsAccount)
               .HasForeignKey(t => t.SavingsAccountId)
               .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}