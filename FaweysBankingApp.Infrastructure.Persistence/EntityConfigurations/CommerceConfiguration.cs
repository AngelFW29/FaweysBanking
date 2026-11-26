using FaweysBankingApp.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaweysBankingApp.Infrastructure.Persistence.EntityConfigurations
{
    public class CommerceConfiguration : IEntityTypeConfiguration<Commerce>
    {
        public void Configure(EntityTypeBuilder<Commerce> builder)
        {
            #region Basic configuration
            builder.HasKey(c => c.Id);
            builder.ToTable("Commerces");
            #endregion

            #region Property & Index configurations
            builder.Property(c => c.Name).IsRequired().HasMaxLength(150);
            builder.Property(c => c.Description).HasMaxLength(500);
            builder.Property(c => c.Email).IsRequired().HasMaxLength(256);
            builder.Property(c => c.PhoneNumber).IsRequired().HasMaxLength(20);
            builder.Property(c => c.Rnc).IsRequired().HasMaxLength(20);
            builder.Property(c => c.CreatedByUserId).IsRequired().HasMaxLength(450);
            builder.Property(c => c.UserId).HasMaxLength(450);
                             
            builder.HasIndex(c => c.Rnc).IsUnique();
            builder.HasIndex(c => c.Email).IsUnique();
            builder.HasIndex(c => c.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
            #endregion
        }
    }
}
