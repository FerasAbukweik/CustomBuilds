using Microsoft.AspNetCore.Identity;

namespace CustomBuilds.Security;

public sealed class StoreUser : IdentityUser<Guid>
{
    public StoreUser()
    {
        Id = Guid.NewGuid();
    }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
