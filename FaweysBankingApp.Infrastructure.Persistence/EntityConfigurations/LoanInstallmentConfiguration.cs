using FaweysBankingApp.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaweysBankingApp.Infrastructure.Persistence.EntityConfigurations
{
    public class LoanInstallmentConfiguration : IEntityTypeConfiguration<LoanInstallment>
    {
        public void Configure(EntityTypeBuilder<LoanInstallment> builder)
        {
            #region Basic configuration
            builder.ToTable("LoanInstallments");
            builder.HasKey(li => li.Id);
            #endregion

            #region Property & Index configurations
            builder.Property(li => li.InstallmentAmount).HasPrecision(18, 2);
            builder.Property(li => li.InterestAmount).HasPrecision(18, 2);
            builder.Property(li => li.CapitalAmount).HasPrecision(18, 2);
            builder.Property(li => li.PendingAmount).HasPrecision(18, 2);
                             
            builder.HasIndex(li => new { li.LoanId, li.InstallmentNumber }).IsUnique();
            builder.HasIndex(li => new { li.PaymentStatus, li.DueDate });
            #endregion
        }
    }
}