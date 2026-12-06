using CustomBuilds.Api.Validation;
using System.ComponentModel.DataAnnotations;
using CustomBuilds.Api.DTOs.Pagination;
using CustomBuilds.Api.DTOs.Accessories;
using CustomBuilds.Api.Filters;
using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Application.Features.Accessories.Commands;
using CustomBuilds.Application.Features.Accessories.Commands.CreateAccessory;
using CustomBuilds.Application.Features.Accessories.Commands.SetAccessoryAvailability;
using CustomBuilds.Application.Features.Accessories.Commands.UpdateAccessory;
using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Features.Accessories.Queries.GetAccessory;
using CustomBuilds.Application.Features.Accessories.Queries.ListAccessories;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Security;
using CustomBuilds.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomBuilds.Api.Controllers;

[ApiController]
[Route("api/accessories")]
public sealed class AccessoriesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> List(
        [FromQuery] LazyRequestDTO page,
        [FromQuery, EnumDataType(typeof(ControllerType))] ControllerType? platform,
        [FromQuery, StringLength(100)] string? search,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new ListAccessoriesQuery(
            page, platform, search, AccountId: User.GetUserId()), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AccessoryDto>> Get(
        Guid id,
        CancellationToken ct = default)
    {
        var item = await mediator.Send(new GetAccessoryQuery(id), ct);
        return item is null ? NotFound() : item;
    }

    [Authorize(Roles = StoreRoles.Admin)]
    [HttpGet("admin")]
    public async Task<IActionResult> ListAdmin(
        [FromQuery] LazyRequestDTO page,
        [FromQuery, StringLength(100)] string? search,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new ListAccessoriesQuery(
            page, Search: search?.Trim().ToLowerInvariant(), IncludeDisabled: true), ct);
        return Ok(result);
    }

    [Authorize(Roles = StoreRoles.Admin)]
    [HttpPost]
    [Transactional]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ImageSizeAttribute.MaxRequestBytes)]
    public async Task<ActionResult<AccessoryDto>> Create(
        [FromForm] AccessoryRequest input,
        CancellationToken ct = default)
    {
        await using var image = input.Image?.OpenReadStream();
        var item = await mediator.Send(new CreateAccessoryCommand(ToValues(input), image), ct);
        return StatusCode(StatusCodes.Status201Created, item);
    }

    [Authorize(Roles = StoreRoles.Admin)]
    [HttpPut("{id}")]
    [Transactional]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ImageSizeAttribute.MaxRequestBytes)]
    public async Task<UpdatedAccessoryDto> Update(
        Guid id,
        [FromForm] UpdateAccessoryRequest input,
        CancellationToken ct = default)
    {
        await using var image = input.Product.Image?.OpenReadStream();
        return await mediator.Send(new UpdateAccessoryCommand(
            id, input.Version, ToValues(input.Product), image, input.Product.RemoveImage), ct);
    }

    [Authorize(Roles = StoreRoles.Admin)]
    [HttpPatch("{id}/availability")]
    [Transactional]
    public Task<Guid> SetAvailability(
        Guid id,
        SetAccessoryAvailabilityRequest input,
        CancellationToken ct = default)
    {
        return mediator.Send(new SetAccessoryAvailabilityCommand(id, input.Version, input.Enabled), ct);
    }

    private static AccessoryValues ToValues(AccessoryRequest input)
    {
        return new(input.Platform, input.Name, input.Category, input.Price, input.Description);
    }
}
