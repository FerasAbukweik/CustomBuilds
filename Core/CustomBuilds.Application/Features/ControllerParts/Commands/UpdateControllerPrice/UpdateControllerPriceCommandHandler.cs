using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Exceptions;
using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Application.Features.ControllerParts.Commands.UpdateControllerPrice;

public sealed class UpdateControllerPriceCommandHandler(IControllerRepository controllers)
    : IRequestHandler<UpdateControllerPriceCommand, Guid>
{
    public async Task<Guid> Handle(
        UpdateControllerPriceCommand request,
        CancellationToken ct = default)
    {
        if (request.BasePrice is not { } price || price != decimal.Round(price, 2))
        {
            throw new BusinessRuleException("Enter a price with at most two decimal places.");
        }

        var controller = await controllers.FindForUpdate(request.Platform, ct)
            ?? throw new NotFoundException("Controller not found.");
        if (controller.Version != request.Version)
        {
            throw new ConflictException("The price changed. Reload the page before editing.");
        }

        controller.BasePrice = price;
        controller.Version = Guid.NewGuid();
        return controller.Version;
    }
}
