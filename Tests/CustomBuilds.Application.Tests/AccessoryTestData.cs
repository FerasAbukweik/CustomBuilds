using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Tests;

internal static class AccessoryTestData
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, AccessoryCategory> Categories = new();

    public const ControllerType Platform = ControllerType.PS5;

    public static AccessoryCategory Category(string name)
    {
        return Categories.GetOrAdd(name, value => new AccessoryCategory(value));
    }
}
