using FaweysBankingApp.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaweysBankingApp.Infrastructure.Persistence.EntityConfigurations
{
    public class LoanConfiguration : IEntityTypeConfiguration<Loan>
    {
        public void Configure(EntityTypeBuilder<Loan> builder)
        {
            #region Basic configuration
            builder.ToTable("Loans");
            builder.HasKey(l => l.Id);
            #endregion

            #region Property & Index configurations
            builder.Property(l => l.LoanNumber).IsRequired().HasMaxLength(9);
            builder.Property(l => l.ClientId).IsRequired().HasMaxLength(450);
            builder.Property(l => l.CreatedByUserId).IsRequired().HasMaxLength(450);
            builder.Property(l => l.CapitalAmount).HasPrecision(18, 2);
            builder.Property(l => l.AnnualInterestRate).HasPrecision(7, 4);

            builder.HasIndex(l => l.LoanNumber).IsUnique();
            builder.HasIndex(l => new { l.ClientId, l.Status });
            #endregion

            #region Relationships
            builder.HasMany(l => l.Installments)
                  .WithOne(li => li.Loan)
                  .HasForeignKey(li => li.LoanId)
                  .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}