using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomBuilds.Persistence.Configurations;

internal sealed class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.Property(cart => cart.Id).HasConversion<CompactGuidConverter>().HasMaxLength(32).ValueGeneratedNever();
        builder.HasIndex(cart => cart.AccountId).IsUnique();
        builder.Property(cart => cart.Version).IsConcurrencyToken();
        builder.HasMany(cart => cart.Items).WithOne(item => item.Cart).HasForeignKey(item => item.CartId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
