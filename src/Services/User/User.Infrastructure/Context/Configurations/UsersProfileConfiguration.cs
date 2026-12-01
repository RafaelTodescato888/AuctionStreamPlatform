using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using User.Domain.Constants.BusinessDomain;
using User.Domain.Entities;

namespace User.Infrastructure.Context.Configurations;

internal sealed class UsersProfileConfiguration : IEntityTypeConfiguration<UsersProfile>
{
    public void Configure(EntityTypeBuilder<UsersProfile> builder)
    {
        builder.Property(y => y.Name).HasMaxLength(UserConstants.MaxNameLength);

        builder.Property(y => y.Email).HasMaxLength(100);
        builder.HasIndex(y => y.Email).IsUnique();

        builder.Property(y => y.Bio).HasMaxLength(UserConstants.MaxBioLength);
    }
}
