using CustomBuilds.Application.Features.Designs.Commands.PublishDesign;
using CustomBuilds.Application.Features.Designs.Commands.UpdateDesign;
using CustomBuilds.Application.Features.Designs.Queries.GetDesign;
using CustomBuilds.Application.Features.Designs.Queries.ListDesigns;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Features.Designs.DTOs;
using CustomBuilds.Api.DTOs.Designs;
using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Api.Filters;
using CustomBuilds.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomBuilds.Api.Controllers;

[ApiController]
[Route("api/designs")]
public sealed class DesignsController(IMediator mediator) : ControllerBase
{
    [Authorize(Roles = StoreRoles.Admin)]
    [HttpPost]
    [Transactional]
    public async Task<IActionResult> Publish(
        PublishDesignRequest input,
        CancellationToken ct = default)
    {
        if (!Enum.IsDefined(input.Platform))
            return BadRequest();

        var result = await mediator.Send(new PublishDesignCommand(
            input.Name, input.Description, input.Platform, input.OptionIds), ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DesignDto>> Get(
        Guid id,
        CancellationToken ct = default)
    {
        var design = await mediator.Send(new GetDesignQuery(id, User.IsAdmin()), ct);

        return design is null ? NotFound() : design;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] DesignListRequest request,
        CancellationToken ct = default)
    {
        return Ok(await mediator.Send(new ListDesignsQuery(request, request.Platform, false, request.Search), ct));
    }

    [Authorize(Roles = StoreRoles.Admin)]
    [HttpGet("admin")]
    public async Task<IActionResult> ListAdmin(
        [FromQuery] DesignListRequest request,
        CancellationToken ct = default)
    {
        return Ok(await mediator.Send(new ListDesignsQuery(request, request.Platform, true), ct));
    }

    [Authorize(Roles = StoreRoles.Admin)]
    [HttpPut("{id}")]
    [Transactional]
    public async Task<IActionResult> Update(
        Guid id,
        EditDesignRequest input,
        CancellationToken ct = default)
    {
        var version = await mediator.Send(new UpdateDesignCommand(
            id, input.Name, input.Description, input.Published, input.Version, input.Selected), ct);
        return Ok(version);
    }
}
