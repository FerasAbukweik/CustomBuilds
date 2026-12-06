namespace CustomBuilds.Domain.Entities;

public static class ControllerTypeExtensions
{
    public static string DisplayName(this ControllerType type)
    {
        return type switch
        {
            ControllerType.PS5 => "PlayStation",
            ControllerType.Xbox => "Xbox",
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }
}
