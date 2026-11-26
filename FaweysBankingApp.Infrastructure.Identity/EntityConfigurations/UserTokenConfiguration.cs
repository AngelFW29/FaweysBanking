using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaweysBankingApp.Infrastructure.Identity.EntityConfigurations
{
    public class UserTokenConfiguration : IEntityTypeConfiguration<UserToken>
    {
        public void Configure(EntityTypeBuilder<UserToken> builder)
        {
            #region Basic configuration
            builder.ToTable("UserTokens");
            builder.HasKey(ut => ut.Id);
            #endregion

            #region Property & Index configurations
            builder.Property(ut => ut.Token).IsRequired().HasMaxLength(512);

            builder.HasIndex(ut => ut.Token).IsUnique();
            #endregion

            #region Relationships
            builder.HasOne(ut => ut.User)
                .WithMany()
                .HasForeignKey(ut => ut.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}