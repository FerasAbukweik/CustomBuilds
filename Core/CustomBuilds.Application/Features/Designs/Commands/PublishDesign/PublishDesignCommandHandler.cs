using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Domain.Exceptions;
using CustomBuilds.Application.Features.Designs.DTOs;

namespace CustomBuilds.Application.Features.Designs.Commands.PublishDesign;

public sealed class PublishDesignCommandHandler(IControllerDesignRepository designCatalog)
    : IRequestHandler<PublishDesignCommand, DesignDto>
{
    public async Task<DesignDto> Handle(
        PublishDesignCommand request,
        CancellationToken ct = default)
    {
        await designCatalog.LockPublish(ct);

        var catalog = await designCatalog.ReadPublishData(request.Platform, request.OptionIds, ct);

        if (catalog is null || catalog.PartCount == 0 || request.OptionIds.Length != catalog.PartCount
            || catalog.Options.Length != catalog.PartCount
            || catalog.Options.Select(option => option.PartId).Distinct().Count() != catalog.PartCount)
            throw new BusinessRuleException("Select a valid option for each controller part.");

        var options = catalog.Options;
        var design = new ControllerDesign
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            ControllerId = catalog.ControllerId,
            Position = (catalog.LastPosition ?? -1) + 1
        };
        design.SelectOptions(options);
        designCatalog.Add(design);
        return DesignDtoMappingExtensions.Map(
            design.Id, request.Platform, design.Name, design.Description, design.Published, design.Version,
            options.Select(option => new DesignOptionRow(
                option.ToPreviewDto(),
                option.Price, option.Visible && option.Stock > 0)).ToArray(),
            false, catalog.BasePrice, catalog.PartCount);
    }
}
