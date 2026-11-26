using FaweysBankingApp.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaweysBankingApp.Infrastructure.Persistence.EntityConfigurations
{
    public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
    {
        public void Configure(EntityTypeBuilder<Transaction> builder)
        {
            #region Basic configuration
            builder.ToTable("Transactions");
            builder.HasKey(t => t.Id);
            #endregion

            #region Property & Index configurations
            builder.Property(t => t.Amount).HasPrecision(18, 2);
            builder.Property(t => t.Origin).IsRequired().HasMaxLength(30);
            builder.Property(t => t.Beneficiary).IsRequired().HasMaxLength(30);
            builder.Property(t => t.ResponsibleUserId).HasMaxLength(450);

            builder.HasIndex(t => new { t.SavingsAccountId, t.CreatedAt });
            builder.HasIndex(t => t.ResponsibleUserId);
            #endregion
        }
    }
}