using CustomBuilds.Application.DTOs;

namespace CustomBuilds.Application.Features.Designs.DTOs;

public sealed record DesignOptionRow(ControllerPreviewOptionDto Preview, decimal Price, bool InStock);
