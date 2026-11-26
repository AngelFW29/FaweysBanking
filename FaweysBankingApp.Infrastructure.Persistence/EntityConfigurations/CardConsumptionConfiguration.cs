using FaweysBankingApp.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaweysBankingApp.Infrastructure.Persistence.EntityConfigurations
{
    public class CardConsumptionConfiguration : IEntityTypeConfiguration<CardConsumption>
    {
        public void Configure(EntityTypeBuilder<CardConsumption> builder)
        {
            #region Basic configuration
            builder.ToTable("CardConsumptions");
            builder.HasKey(ccp => ccp.Id);
            #endregion

            #region Property & Index configurations
            builder.Property(ccp => ccp.Amount).HasPrecision(18, 2);

            builder.HasIndex(ccp => new { ccp.CreditCardId, ccp.CreatedAt });
            #endregion

            #region Relationships
            builder.HasOne(ccp => ccp.Commerce)
               .WithMany()
               .HasForeignKey(ccp => ccp.CommerceId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}