using CustomBuilds.Application.Features.ControllerParts.Queries.GetControllerPrice;
using CustomBuilds.Application.Features.ControllerParts.Commands.UpdateControllerPrice;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Api.DTOs.ControllerParts;
using CustomBuilds.Api.Filters;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomBuilds.Api.Controllers;

[ApiController]
[Route("api/controllers")]
public sealed class ControllersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public Task<ControllerPriceDto[]> List(CancellationToken ct = default)
    {
        return mediator.Send(new ListControllersQuery(), ct);
    }

    [HttpGet("{platform}")]
    public async Task<ActionResult<ControllerPriceDto>> Get(
        ControllerType platform,
        CancellationToken ct = default)
    {
        var price = await mediator.Send(new GetControllerPriceQuery(platform), ct);

        return price is null ? NotFound() : price;
    }

    [HttpPut("{platform}"), Authorize(Roles = StoreRoles.Admin)]
    [Transactional]
    public async Task<IActionResult> Update(
        ControllerType platform,
        EditControllerPriceRequest input,
        CancellationToken ct = default)
    {
        return Ok(await mediator.Send(new UpdateControllerPriceCommand(platform, input.Version, input.BasePrice), ct));
    }
}
