using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Security;

public sealed class ApplicationSecurityDbContext(DbContextOptions<ApplicationSecurityDbContext> options)
    : IdentityDbContext<StoreUser, StoreRole, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationSecurityDbContext).Assembly);
    }
}
