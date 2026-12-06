using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomBuilds.Persistence.Configurations;

internal sealed class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_CartItems_ItemReference",
            "([AccessoryId] IS NOT NULL AND [DesignId] IS NULL) OR ([AccessoryId] IS NULL AND [DesignId] IS NOT NULL)"));

        builder.Property(item => item.Id).HasConversion<CompactGuidConverter>().HasMaxLength(32).ValueGeneratedNever();
        builder.Property(item => item.Type).HasComputedColumnSql(
            $"CASE WHEN [AccessoryId] IS NOT NULL THEN {(int)ItemType.Accessory} ELSE {(int)ItemType.Design} END",
            stored: true);
        builder.Property(item => item.CartId).HasConversion<CompactGuidConverter>().HasMaxLength(32);
        builder.Property(item => item.AccessoryId).HasConversion<CompactGuidConverter>().HasMaxLength(64);
        builder.Property(item => item.DesignId).HasConversion<CompactGuidConverter>().HasMaxLength(64);

        builder.HasOne(item => item.Accessory).WithMany().HasForeignKey(item => item.AccessoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Design).WithMany().HasForeignKey(item => item.DesignId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
