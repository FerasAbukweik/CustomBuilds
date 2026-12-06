namespace CustomBuilds.Security.Options;

internal sealed class AdminSeedOptions
{
    public const string SectionName = "AdminSeed";

    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}
