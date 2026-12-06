using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomBuilds.Persistence.Configurations;

internal sealed class ImageConfiguration : IEntityTypeConfiguration<Image>
{
    public void Configure(EntityTypeBuilder<Image> builder)
    {
        builder.Property(image => image.Id).ValueGeneratedNever();
        builder.Property(image => image.PublicId).HasMaxLength(255);
        builder.Property(image => image.Url).HasMaxLength(2048);
        builder.HasIndex(image => image.PublicId).IsUnique();
    }
}
