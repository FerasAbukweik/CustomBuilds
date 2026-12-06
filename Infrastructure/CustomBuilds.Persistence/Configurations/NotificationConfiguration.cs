using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomBuilds.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.Property(notification => notification.Id).ValueGeneratedNever();
        builder.Property(notification => notification.OrderId).HasConversion<CompactGuidConverter>();
        builder.HasOne<Order>().WithMany().HasForeignKey(notification => notification.OrderId);
        builder.HasIndex(notification => new { notification.AccountId, notification.CreatedAt, notification.Id })
            .IsDescending(false, true, true);
    }
}
