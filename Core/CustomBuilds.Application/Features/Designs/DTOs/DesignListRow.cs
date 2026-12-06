using CustomBuilds.Domain.Entities;
namespace CustomBuilds.Application.Features.Designs.DTOs;

public sealed record DesignListRow(
    Guid Id,
    ControllerType Platform,
    string Name,
    string Description,
    bool Published,
    Guid Version,
    bool Selected,
    DesignOptionRow[] PartOptions,
    decimal? BasePrice,
    int RequiredPartCount)
{
    public DesignDto ToDto()
    {
        return DesignDtoMappingExtensions.Map(Id, Platform, Name, Description, Published, Version,
            PartOptions, Selected, BasePrice, RequiredPartCount);
    }
}
