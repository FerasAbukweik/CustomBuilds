using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomBuilds.Persistence.Configurations;

internal sealed class ControllerConfiguration : IEntityTypeConfiguration<Controller>
{
    public void Configure(EntityTypeBuilder<Controller> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Controllers_Type", "[Type] IN (1, 2)"));
        builder.Property(controller => controller.Id).ValueGeneratedNever();
        builder.HasIndex(controller => controller.Type).IsUnique();
        builder.Property(controller => controller.Name).HasMaxLength(100);
        builder.Property(price => price.BasePrice).HasPrecision(12, 2);
        builder.Property(price => price.Version).IsConcurrencyToken();
    }
}

internal sealed class AccessoryCategoryConfiguration : IEntityTypeConfiguration<AccessoryCategory>
{
    public void Configure(EntityTypeBuilder<AccessoryCategory> builder)
    {
        builder.Property(category => category.Id).ValueGeneratedNever();
        builder.Property(category => category.Name).HasMaxLength(50);
        builder.Property(category => category.NormalizedName).HasMaxLength(50);
        builder.HasIndex(category => category.NormalizedName).IsUnique();
    }
}

internal sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.Property(address => address.Id).ValueGeneratedNever();
        builder.Property(address => address.Text).HasMaxLength(300);
    }
}

internal sealed class ControllerPartConfiguration : IEntityTypeConfiguration<ControllerPart>
{
    public void Configure(EntityTypeBuilder<ControllerPart> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_ControllerParts_ControllerType", "[ControllerType] IN (1, 2)"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("Key").HasConversion<CompactGuidConverter>().HasMaxLength(150).ValueGeneratedNever();
        builder.HasIndex(x => new { x.ControllerType, x.Name }).IsUnique();
        builder.Property(x => x.ControllerSide).HasMaxLength(5);
        builder.Property(x => x.Name).HasMaxLength(150);
        builder.Property(x => x.DefaultOptionId).HasConversion<CompactGuidConverter>().HasMaxLength(64);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasMany(x => x.Options).WithOne(x => x.Part).HasForeignKey(x => x.PartId);
        builder.Navigation(x => x.Options).HasField("options").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
    }
}

internal sealed class PartOptionConfiguration : IEntityTypeConfiguration<PartOption>
{
    public void Configure(EntityTypeBuilder<PartOption> builder)
    {
        builder.HasKey(x => new { x.PartId, x.Id });
        builder.Property(x => x.PartId).HasColumnName("PartKey").HasConversion<CompactGuidConverter>().HasMaxLength(150);
        builder.Property(x => x.Id).HasConversion<CompactGuidConverter>().HasMaxLength(64).ValueGeneratedNever();
        builder.Property(x => x.Price).HasPrecision(12, 2);
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.Color).HasMaxLength(64);
        builder.HasOne(x => x.ThumbnailImage).WithMany().HasForeignKey(x => x.ThumbnailImageId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.FrontImage).WithMany().HasForeignKey(x => x.FrontImageId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RearImage).WithMany().HasForeignKey(x => x.RearImageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ControllerDesignConfiguration : IEntityTypeConfiguration<ControllerDesign>
{
    public void Configure(EntityTypeBuilder<ControllerDesign> builder)
    {
        builder.HasOne(design => design.Controller).WithMany().HasForeignKey(design => design.ControllerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Id).HasConversion<CompactGuidConverter>().HasMaxLength(64).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(600);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasMany(x => x.PartOptions).WithMany().UsingEntity<Dictionary<string, object>>(
            nameof(ApplicationDbContext.DesignPartOptions),
            option =>
            {
                option.Property<Guid>("PartKey").HasConversion<CompactGuidConverter>().HasMaxLength(150);
                option.Property<Guid>("PartOptionId").HasConversion<CompactGuidConverter>().HasMaxLength(64);

                return option.HasOne<PartOption>().WithMany().HasPrincipalKey(item => new { item.PartId, item.Id })
                    .HasForeignKey("PartKey", "PartOptionId").OnDelete(DeleteBehavior.Restrict);
            },
            design => design.HasOne<ControllerDesign>().WithMany().HasForeignKey("DesignId"),
            link =>
            {
                link.HasKey("DesignId", "PartKey", "PartOptionId");
            });
    }
}

internal sealed class SelectedDesignConfiguration : IEntityTypeConfiguration<SelectedDesign>
{
    public void Configure(EntityTypeBuilder<SelectedDesign> builder)
    {
        builder.ToTable("selected_designs");
        builder.Property(x => x.Id).HasConversion<CompactGuidConverter>().HasMaxLength(64).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.DesignId).HasConversion<CompactGuidConverter>().HasMaxLength(64);
        builder.HasIndex(x => x.DesignId).IsUnique();
        builder.HasOne<ControllerDesign>().WithMany().HasForeignKey(x => x.DesignId);
    }
}

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(x => x.Id).HasConversion<CompactGuidConverter>().ValueGeneratedNever();
        builder.HasOne(x => x.ShippingAddress).WithMany().HasForeignKey(x => x.AddressId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Carrier).HasMaxLength(64);
        builder.Property(x => x.TrackingNumber).HasMaxLength(100);
        builder.Property(x => x.Currency).HasMaxLength(3);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Total).HasPrecision(14, 2);
        builder.Property(x => x.Delivery).HasPrecision(12, 2);
        builder.HasIndex(x => x.AccountId);
        builder.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.OrderId);
        builder.Navigation(x => x.Items).HasField("items").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
    }
}

internal sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_OrderItems_ItemType",
            "([Type] = 1 AND [AccessoryId] IS NOT NULL AND [DesignId] IS NULL) OR ([Type] = 2 AND [AccessoryId] IS NULL AND [DesignId] IS NOT NULL)"));
        builder.HasKey(x => x.Key);
        builder.Property(x => x.Key).HasConversion<CompactGuidConverter>().HasMaxLength(32).ValueGeneratedNever();
        builder.Property(x => x.OrderId).HasConversion<CompactGuidConverter>();
        builder.Property(x => x.ItemPrice).HasPrecision(12, 2);
        builder.Property(x => x.AccessoryId).HasConversion<CompactGuidConverter>().HasMaxLength(64);
        builder.Property(x => x.DesignId).HasConversion<CompactGuidConverter>().HasMaxLength(64);
        builder.HasOne(x => x.Accessory).WithMany().HasForeignKey(x => x.AccessoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Design).WithMany().HasForeignKey(x => x.DesignId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AccessoryConfiguration : IEntityTypeConfiguration<Accessory>
{
    public void Configure(EntityTypeBuilder<Accessory> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Accessories_ControllerType", "[ControllerType] IN (1, 2)"));
        builder.Property(x => x.Id).HasConversion<CompactGuidConverter>().HasMaxLength(64).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.Contents).HasMaxLength(1000);
        builder.HasOne(x => x.ProductImage).WithMany().HasForeignKey(x => x.ProductImageId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.ProductImage).AutoInclude();
        builder.Navigation(x => x.Category).AutoInclude();
        builder.Property(x => x.Price).HasPrecision(12, 2);
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
