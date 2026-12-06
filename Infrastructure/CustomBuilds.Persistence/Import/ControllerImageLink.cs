namespace CustomBuilds.Persistence.Import;

internal sealed record ControllerImageLink(
    string Platform,
    string Part,
    int SourceIndex,
    string? Front,
    string? Rear);
