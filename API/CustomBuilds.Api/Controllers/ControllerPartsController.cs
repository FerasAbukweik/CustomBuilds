using CustomBuilds.Api.Validation;
using CustomBuilds.Application.Features.ControllerParts.Commands.CreatePart;
using CustomBuilds.Application.Features.ControllerParts.Queries.ListStudioParts;
using CustomBuilds.Application.Features.ControllerParts.Queries.ListSelectedPartOptions;
using CustomBuilds.Application.Features.ControllerParts.Queries.ListLowStockOptions;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Api.DTOs.Pagination;
using CustomBuilds.Api.DTOs.ControllerParts;
using CustomBuilds.Api.Filters;
using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Application.Features.ControllerParts.Commands.UpdatePart;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Features.ControllerParts.Queries.ListPartOptions;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomBuilds.Api.Controllers;

[ApiController]
[Route("api/controller-parts")]
public sealed class ControllerPartsController(IMediator mediator) : ControllerBase
{
    [HttpGet("studio/{platform}")]
    public async Task<ActionResult<PartInventoryDto[]>> Studio(
        ControllerType platform,
        CancellationToken ct = default)
    {
        if (!Enum.IsDefined(platform))
            return NotFound();

        return await mediator.Send(new ListStudioPartsQuery(platform, User.IsAdmin()), ct);
    }

    [HttpGet("options/selected/{designId:guid}")]
    public async Task<ActionResult<PartOptionDto[]>> SelectedOptions(
        Guid designId,
        CancellationToken ct = default)
    {
        var options = await mediator.Send(new ListSelectedPartOptionsQuery(designId, User.IsAdmin()), ct);
        return options is null ? NotFound() : options;
    }

    [HttpGet("options")]
    public Task<LazyResponseDTO<PartOptionDto>> Options(
        [FromQuery] Guid partId,
        [FromQuery] LazyRequestDTO page,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(0, int.MaxValue)] int? position,
        CancellationToken ct = default)
    {
        return mediator.Send(new ListPartOptionsQuery(partId, page, User.IsAdmin(), position), ct);
    }

    [HttpGet("low-stock"), Authorize(Roles = StoreRoles.Admin)]
    public Task<LazyResponseDTO<LowStockOptionDTO>> LowStock(CancellationToken ct = default)
    {
        return mediator.Send(new ListLowStockOptionsQuery(), ct);
    }

    [HttpPost, Authorize(Roles = StoreRoles.Admin)]
    [Transactional]
    public Task<PartInventoryDto> Create(CreatePartRequest input, CancellationToken ct = default)
    {
        return mediator.Send(new CreatePartCommand(input.ControllerId, input.Name, input.Side, input.DisplayOrder), ct);
    }

    [HttpPut, Authorize(Roles = StoreRoles.Admin)]
    [Transactional]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ImageSizeAttribute.MaxRequestBytes)]
    public async Task<UpdatedPartOptionDto> Update(
        [FromForm] UpdatePartRequest input,
        CancellationToken ct = default)
    {
        var option = input.Option;
        await using var thumbnail = option.Thumbnail?.OpenReadStream();
        return await mediator.Send(new UpdatePartCommand(input.PartId, input.Version, input.Id,
            new PartOptionValues(option.Name, option.Price, option.Stock, option.Visible), thumbnail, option.RemoveThumbnail), ct);
    }
}
