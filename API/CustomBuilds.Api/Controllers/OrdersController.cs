using System.ComponentModel.DataAnnotations;
using CustomBuilds.Api.DTOs.Orders;
using CustomBuilds.Api.DTOs.Pagination;
using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Api.Filters;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Customers.DTOs;
using CustomBuilds.Application.Features.Customers.Queries.ListCustomers;
using CustomBuilds.Application.Features.Orders.Commands.AdvanceOrder;
using CustomBuilds.Application.Features.Orders.Commands.CheckoutCart;
using CustomBuilds.Application.Features.Orders.Commands.DisableShippingAddress;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Features.Orders.Queries.GetOrder;
using CustomBuilds.Application.Features.Orders.Queries.GetOrderOverview;
using CustomBuilds.Application.Features.Orders.Queries.ListAdminOrders;
using CustomBuilds.Application.Features.Orders.Queries.ListOrderStageTotals;
using CustomBuilds.Application.Features.Orders.Queries.ListOrders;
using CustomBuilds.Application.Features.Orders.Queries.ListShippingAddresses;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CustomBuilds.Api.Controllers;

[ApiController, Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/orders")]
public sealed class OrdersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<LazyResponseDTO<OrderDto>>> List(
        [FromQuery] LazyRequestDTO page,
        [FromQuery, StringLength(100)] string? search,
        CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        return await mediator.Send(new ListOrdersQuery(userId, page, search), ct);
    }

    [HttpGet("shipping-addresses")]
    public async Task<ActionResult<LazyResponseDTO<ShippingAddressDto>>> ShippingAddresses(
        [FromQuery] LazyRequestDTO page,
        CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        return await mediator.Send(new ListShippingAddressesQuery(userId, page), ct);
    }

    [HttpPatch("shipping-addresses/{addressId:guid}/disable")]
    [Transactional]
    public async Task<IActionResult> DisableShippingAddress(
        Guid addressId,
        CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        return await mediator.Send(new DisableShippingAddressCommand(userId, addressId), ct)
            ? NoContent()
            : NotFound();
    }

    [HttpPost("checkout")]
    [Transactional, PublishNotifications]
    public async Task<ActionResult<OrderDto>> Checkout(
        CheckoutRequest input,
        CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var order = await mediator.Send(new CheckoutCartCommand(userId, input.Address, input.Express), ct);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDto>> Get(
        Guid id,
        CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var order = await mediator.Send(new GetOrderQuery(id, userId), ct);
        return order is null ? NotFound() : order;
    }

    [HttpGet("admin"), Authorize(Roles = StoreRoles.Admin)]
    public Task<LazyResponseDTO<OrderDto>> AdminOrders(
        [FromQuery] AdminOrdersListRequest page,
        CancellationToken ct = default)
    {
        return mediator.Send(new ListAdminOrdersQuery(page)
        {
            AccountId = page.AccountId,
            FromDate = page.FromDate,
            OrderId = page.OrderId,
            Search = page.Search,
            Status = page.Status
        }, ct);
    }

    [HttpGet("customers"), Authorize(Roles = StoreRoles.Admin)]
    public Task<LazyResponseDTO<CustomerDto>> Customers(
        [FromQuery] LazyRequestDTO page,
        CancellationToken ct = default)
    {
        return mediator.Send(new ListCustomersQuery(page), ct);
    }

    [HttpGet("admin/overview"), Authorize(Roles = StoreRoles.Admin)]
    public Task<OrderOverviewDTO> Overview(
        [FromQuery, BindRequired] DateTimeOffset from,
        [FromQuery, BindRequired] DateTimeOffset to,
        CancellationToken ct = default)
    {
        return mediator.Send(new GetOrderOverviewQuery(from, to), ct);
    }

    [HttpGet("admin/stage-totals"), Authorize(Roles = StoreRoles.Admin)]
    public Task<OrderStageTotalDTO[]> StageTotals(CancellationToken ct = default)
    {
        return mediator.Send(new ListOrderStageTotalsQuery(), ct);
    }

    [HttpPatch("{id:guid}/fulfillment"), Authorize(Roles = StoreRoles.Admin)]
    [Transactional, PublishNotifications]
    public Task<Guid> Advance(
        Guid id,
        AdvanceOrderRequest input,
        CancellationToken ct = default)
    {
        return mediator.Send(new AdvanceOrderCommand(id, input.Version, input.Stage, input.Carrier, input.TrackingNumber), ct);
    }
}
