using Microsoft.AspNetCore.Identity;

namespace CustomBuilds.Security;

public sealed class StoreRole : IdentityRole<Guid>
{
    public StoreRole()
    {
        Id = Guid.NewGuid();
    }
}
