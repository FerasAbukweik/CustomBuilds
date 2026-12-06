using CustomBuilds.Application.Features.Designs.DTOs;
using System.Linq.Expressions;
using System.Text.Json.Serialization;
using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Orders.DTOs;

public sealed record OrderDto(
    Guid Id,
    OrderLineDto[] Items,
    decimal Delivery,
    decimal Total,
    DateTimeOffset PlacedAt,
    OrderStatus Stage,
    Guid Version,
    string? Carrier,
    string? TrackingNumber,
    OrderCustomerDto? Customer,
    string Address)
{
    [JsonIgnore]
    public Guid AccountId { get; init; }
}

public static class OrderDtoMappingExtensions
{
    public static Expression<Func<Order, OrderDto>> Projection { get; } = order => new OrderDto(
        order.Id,
        order.Items.OrderBy(line => line.Key).Select(line => new OrderLineDto(
            line.Accessory != null ? line.Accessory.Name : line.Design!.Name,
            line.ItemPrice,
            line.Qty,
            line.Qty * line.ItemPrice,
            line.Accessory != null
                ? (line.Accessory.ProductImage == null ? "" : line.Accessory.ProductImage.Url)
                : "",
            line.Design == null ? null : line.Design.Controller.Type,
            line.Accessory != null ? line.Accessory.Category.Name : line.Design!.Description,
            line.Design == null ? Array.Empty<string>() : line.Design.PartOptions
                .Where(option => option.Position > 0).OrderBy(option => option.Part.Name)
                .Select(option => option.Name).ToArray(),
            line.Design == null ? null : line.Design.PartOptions.Select(option => new DesignLayerDto(
                option.Part.Name, option.Position,
                option.FrontImage == null ? null : option.FrontImage.Url,
                option.RearImage == null ? null : option.RearImage.Url)).ToArray())).ToArray(),
        order.Delivery,
        order.Total,
        order.PlacedAt,
        order.Status,
        order.Version,
        order.Carrier,
        order.TrackingNumber,
        null,
        order.ShippingAddress.Text) { AccountId = order.AccountId };

    private static readonly Func<Order, OrderDto> Map = Projection.Compile();

    public static OrderDto ToDto(this Order order)
    {
        return Map(order);
    }

    public static OrderDto WithCustomer(this OrderDto order, AccountProfile? user)
    {
        return order with { Customer = user is null ? null : new OrderCustomerDto(user.Username, user.Email) };
    }
}
