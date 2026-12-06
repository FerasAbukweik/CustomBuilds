using CustomBuilds.Application.DTOs;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Features.ControllerParts;

namespace CustomBuilds.Application.Features.Designs.DTOs;

public sealed record DesignDto(
    Guid Id,
    string Name,
    string Description,
    bool Published,
    Guid Version,
    bool Selected,
    ControllerPreviewDto Preview,
    decimal? Price,
    bool Available);

public static class DesignDtoMappingExtensions
{
    public static DesignDto Map(
        Guid id,
        ControllerType platform,
        string name,
        string description,
        bool published,
        Guid version,
        DesignOptionRow[] partOptions,
        bool selected,
        decimal? basePrice = null,
        int requiredPartCount = 0)
    {
        var options = partOptions.ToDictionary(selection => selection.Preview.Part, selection => selection.Preview.Position);
        var complete = basePrice.HasValue && requiredPartCount > 0 && options.Count == requiredPartCount;
        var available = complete && partOptions.All(selection =>
            ControllerBuildOptions.IsAvailable(selection.Preview.Part, key => options.TryGetValue(key, out var position) ? position : null)
                ? selection.InStock
                : selection.Preview.Position == 0);

        return new DesignDto(id, name, description, published, version,
            selected, new ControllerPreviewDto(platform, partOptions.Select(option => option.Preview).ToArray()),
            complete ? basePrice + partOptions.Sum(option => option.Price) : null, available);
    }
}
