using CustomBuilds.Application.Features.Carts.DTOs;
using System.ComponentModel.DataAnnotations;
using CustomBuilds.Api.DTOs.Pagination;
using CustomBuilds.Api.DTOs.Carts;
using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Api.Filters;
using CustomBuilds.Application.Features.Carts.Commands.AddCartItem;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Features.Carts.Commands.SetCartItemQuantity;
using CustomBuilds.Application.Features.Carts.Queries.GetCart;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomBuilds.Api.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/cart")]
public sealed class CartController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<CartPageDto>> Get(
        [FromQuery] LazyRequestDTO page,
        [FromQuery, StringLength(100)] string? search,
        CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } accountId)
        {
            return Unauthorized();
        }

        return await mediator.Send(new GetCartQuery(accountId, page, search), ct);
    }

    [HttpPost("items")]
    [Authorize]
    [Transactional]
    public async Task<IActionResult> Add(
        AddCartItemRequest input,
        CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } accountId)
        {
            return Unauthorized();
        }

        var result = await mediator.Send(new AddCartItemCommand(
            accountId, input.Platform, input.SelectedPartIds, input.AccessoryId, input.Quantity), ct);

        return Ok(result);
    }

    [HttpPut("items/{id}")]
    [Authorize]
    [Transactional]
    public async Task<IActionResult> SetQuantity(
        Guid id,
        CartQuantityRequest input,
        CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } accountId)
        {
            return Unauthorized();
        }

        await mediator.Send(new SetCartItemQuantityCommand(accountId, id, input.Quantity), ct);
        return NoContent();
    }
}
