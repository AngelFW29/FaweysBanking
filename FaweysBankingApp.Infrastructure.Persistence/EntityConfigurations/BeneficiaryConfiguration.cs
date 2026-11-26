using FaweysBankingApp.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaweysBankingApp.Infrastructure.Persistence.EntityConfigurations
{
    public class BeneficiaryConfiguration : IEntityTypeConfiguration<Beneficiary>
    {
        public void Configure(EntityTypeBuilder<Beneficiary> builder)
        {
            #region Basic configuration
            builder.ToTable("Beneficiaries");
            builder.HasKey(b => b.Id);
            #endregion

            #region Property & Index configurations
            builder.Property(b => b.ClientId).IsRequired().HasMaxLength(450);

            builder.HasIndex(b => new { b.ClientId, b.BeneficiaryAccountId }).IsUnique();
            #endregion

            #region Relationships
            builder.HasOne(b => b.BeneficiaryAccount)
                .WithMany()
                .HasForeignKey(b => b.BeneficiaryAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}