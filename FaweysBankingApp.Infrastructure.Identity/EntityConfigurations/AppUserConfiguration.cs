using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaweysBankingApp.Infrastructure.Identity.EntityConfigurations
{
    public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
    {
        public void Configure(EntityTypeBuilder<AppUser> builder)
        {
            #region Property & Index configurations
            builder.Property(ap => ap.FirstName).IsRequired().HasMaxLength(100);
            builder.Property(ap => ap.LastName).IsRequired().HasMaxLength(100);
            builder.Property(ap => ap.IdCard).IsRequired().HasMaxLength(20);
                                   
            builder.HasIndex(ap => ap.IdCard).IsUnique();
            builder.HasIndex(ap => ap.CreatedAt);
            #endregion
        }
    }
}