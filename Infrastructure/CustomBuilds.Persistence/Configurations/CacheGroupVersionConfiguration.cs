using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Persistence.Caching;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomBuilds.Persistence.Configurations;

internal sealed class CacheGroupVersionConfiguration : IEntityTypeConfiguration<CacheGroupVersion>
{
    public void Configure(EntityTypeBuilder<CacheGroupVersion> builder)
    {
        builder.ToTable("CacheGroupVersions");
        builder.HasKey(group => group.Name);
        builder.Property(group => group.Name).HasMaxLength(64);

        builder.HasData(
            new CacheGroupVersion { Name = CacheGroups.Accessories },
            new CacheGroupVersion { Name = CacheGroups.ControllerParts },
            new CacheGroupVersion { Name = CacheGroups.ControllerPrices },
            new CacheGroupVersion { Name = CacheGroups.Designs },
            new CacheGroupVersion { Name = CacheGroups.OrderReports });
    }
}
