using CustomBuilds.Domain.Entities;
using CustomBuilds.Persistence.Caching;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    internal DbSet<CacheGroupVersion> CacheGroupVersions => Set<CacheGroupVersion>();

    public DbSet<Image> Images => Set<Image>();

    public DbSet<Accessory> Accessories => Set<Accessory>();

    public DbSet<Controller> Controllers => Set<Controller>();
    public DbSet<AccessoryCategory> Categories => Set<AccessoryCategory>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<ControllerPart> ControllerParts => Set<ControllerPart>();
    public DbSet<PartOption> PartOptions => Set<PartOption>();
    public DbSet<ControllerDesign> Designs => Set<ControllerDesign>();
    public DbSet<Dictionary<string, object>> DesignPartOptions => Set<Dictionary<string, object>>(nameof(DesignPartOptions));
    public DbSet<SelectedDesign> SelectedDesigns => Set<SelectedDesign>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderItems => Set<OrderLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
