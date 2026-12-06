using CustomBuilds.Application.Contracts.Notifications;
using CustomBuilds.Domain.Exceptions;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Features.Carts.DTOs;
using CustomBuilds.Application.Features.ControllerParts;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Exceptions;

namespace CustomBuilds.Application.Features.Orders.Commands.PlaceOrder;

public sealed class PlaceOrderCommandHandler(
    IOrderRepository orders,
    INotificationService notifications)
    : IRequestHandler<PlaceOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(
        PlaceOrderCommand request,
        CancellationToken ct = default)
    {
        var enabled = await orders.FindEnabledAddresses(request.AccountId, ct);
        var text = request.Address.Trim();
        var address = enabled.FirstOrDefault(item => string.Equals(item.Text, text, StringComparison.OrdinalIgnoreCase));
        if (address is null)
        {
            if (enabled.Length >= Address.MaxEnabledPerAccount)
                throw new ConflictException("Disable a saved address before adding a new one. You can keep up to 6 addresses.");

            address = new Address(text);
        }

        var lines = request.Items.Select(BuildLine).ToArray();
        var order = new Order(request.AccountId, address, request.Express, lines);
        orders.Add(order);
        notifications.Add(order);
        return order.ToDto();
    }

    private static OrderLine BuildLine(CheckoutCartItem row)
    {
        var item = row.Item;
        if (item.Accessory is { } accessory)
        {
            if (!accessory.Enabled)
                throw new ConflictException("An accessory is no longer available.");

            return new OrderLine(accessory, item.Quantity);
        }

        var design = item.Design;
        if (design is null || design.Controller is not { } controller || row.RequiredPartCount == 0
            || design.PartOptions.Count != row.RequiredPartCount
            || design.PartOptions.Select(option => option.PartId).Distinct().Count() != row.RequiredPartCount
            || design.PartOptions.Any(option => option.Part.ControllerType != controller.Type))
            throw new BusinessRuleException("Reconfigure the controller before placing the order.");

        var selections = design.PartOptions.ToDictionary(option => option.Part.Name);
        var basePrice = controller.BasePrice;
        var configuration = ControllerBuildOptions.ToConfiguration(controller.Type, basePrice, selections);

        foreach (var option in configuration.Options)
            selections[option.Part].Part.Reserve(option.OptionId, item.Quantity);

        return new OrderLine(design, basePrice + design.PartOptions.Sum(option => option.Price), item.Quantity);
    }
}
