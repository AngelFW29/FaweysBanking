using FaweysBankingApp.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaweysBankingApp.Infrastructure.Persistence.EntityConfigurations
{
    public class CreditCardConfiguration : IEntityTypeConfiguration<CreditCard>
    {
        public void Configure(EntityTypeBuilder<CreditCard> builder)
        {
            #region Basic configuration
            builder.ToTable("CreditCards");
            builder.HasKey(cc => cc.Id);
            #endregion

            #region Property & Index configurations
            builder.Property(cc => cc.CardNumber).IsRequired().HasMaxLength(16);
            builder.Property(cc => cc.CvcHash).IsRequired().HasMaxLength(64);
            builder.Property(cc => cc.ExpirationDate).IsRequired().HasMaxLength(5);
            builder.Property(cc => cc.CreditLimit).HasPrecision(18, 2);
            builder.Property(cc => cc.CurrentDebt).HasPrecision(18, 2);
            builder.Property(cc => cc.ClientId).IsRequired().HasMaxLength(450);
            builder.Property(cc => cc.CreatedByUserId).IsRequired().HasMaxLength(450);
            builder.Ignore(cc => cc.AvailableCredit);

            builder.HasIndex(cc => cc.CardNumber).IsUnique();
            builder.HasIndex(cc => cc.ClientId);
            #endregion

            #region Relationships
            builder.HasMany(cc => cc.Consumptions)
               .WithOne(c => c.CreditCard)
               .HasForeignKey(c => c.CreditCardId)
               .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}