using CustomBuilds.Application.Contracts.Notifications;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Exceptions;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Features.ControllerParts.Queries.GetCheckoutBuildQuote;
using CustomBuilds.Application.Features.Orders.Commands.PlaceOrder;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class PlaceOrderHandlerTests
{
    private readonly Mock<IOrderRepository> orders = new();
    public PlaceOrderHandlerTests()
    {
        orders.Setup(repository => repository.FindEnabledAddresses(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Address>());
    }

    private PlaceOrderCommandHandler Handler => new(orders.Object, Mock.Of<INotificationService>());

    [Fact]
    public async Task CheckoutUsesPersistedPricesAndStagesOneOrder()
    {
        // Arrange
        var product = new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Carry Case", AccessoryTestData.Category("Cases"), 29m, null, null);
        const ControllerType controller = ControllerType.Xbox;
        var optionId = Guid.NewGuid();
        var part = new ControllerPart(controller, "xbox:Front shell", [new(optionId, "Standard", 0m, 8, true, "", null)]);
        var catalogController = new Controller { Type = controller, Name = "Xbox", BasePrice = 200m };
        var design = ControllerDesign.CreateCartBuild(catalogController, part.Options);
        var request = new PlaceOrderCommand(Guid.NewGuid(), "1 Main Street", true,
            [new(new CartItem(product, 2), 0), new(new CartItem(design, 1), 1)]);

        // Act
        var order = await Handler.Handle(request, CancellationToken.None);

        // Assert
        order.Total.Should().Be(266m);

        order.Items.Select(line => line.ItemPrice).Should().BeEquivalentTo(new[] { 29m, 200m });
        part.Options[0].Stock.Should().Be(7);
        orders.Verify(x => x.Add(It.Is<Order>(saved => saved.Id == order.Id && saved.AccountId == request.AccountId)), Times.Once);
    }

    [Fact]
    public async Task DisabledAccessoryPreventsOrderFromBeingStaged()
    {
        // Arrange
        var product = new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Carry Case", AccessoryTestData.Category("Cases"), 29m, null, null);
        product.SetAvailability(false);
        var request = new PlaceOrderCommand(Guid.NewGuid(), "1 Main Street", false, [new(new CartItem(product, 1), 0)]);

        // Act
        var place = () => Handler.Handle(request, CancellationToken.None);

        // Assert
        await place.Should().ThrowAsync<ConflictException>();
        orders.Verify(x => x.Add(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public void ReservingControllerStockUpdatesVersionAndEnforcesAvailableQuantity()
    {
        // Arrange
        var inventory = new ControllerPart(ControllerType.Xbox, "xbox:Front shell",
            [new(Guid.NewGuid(), "Black", 0m, 2, true, "#222222", null)]);
        var originalVersion = inventory.Version;

        // Act
        inventory.Reserve(0, 2);

        // Assert
        inventory.Options[0].Stock.Should().Be(0);
        inventory.Version.Should().NotBe(originalVersion);
        var reserveAgain = () => inventory.Reserve(0, 1);
        reserveAgain.Should().Throw<DomainConflictException>();
    }
}
