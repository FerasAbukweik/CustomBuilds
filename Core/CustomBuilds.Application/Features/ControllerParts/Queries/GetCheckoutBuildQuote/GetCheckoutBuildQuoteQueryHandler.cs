using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.GetCheckoutBuildQuote;

public sealed class GetCheckoutBuildQuoteQueryHandler(
    IControllerPartRepository controllerParts) : IRequestHandler<GetCheckoutBuildQuoteQuery, ControllerBuildPriceDto>
{
    private const string InvalidBuild = "Reconfigure the controller before placing the order.";

    public async Task<ControllerBuildPriceDto> Handle(
        GetCheckoutBuildQuoteQuery request,
        CancellationToken ct = default)
    {
        var selection = await controllerParts.ListSelections(request.ControllerType, request.PartOptionIds, ct)
            ?? throw new BusinessRuleException(InvalidBuild);
        var controller = selection.Controller;
        var parts = selection.Parts;
        var selectedIds = request.PartOptionIds.ToHashSet();
        if (parts.Length == 0 || selectedIds.Count != parts.Length || selectedIds.Count != request.PartOptionIds.Length)
        {
            throw new BusinessRuleException(InvalidBuild);
        }

        var selections = new Dictionary<string, PartOption>(parts.Length, StringComparer.Ordinal);
        foreach (var part in parts)
        {
            // Tracking can retain options from an earlier line in the same order.
            var option = part.Options.FirstOrDefault(option => selectedIds.Contains(option.Id));
            if (option is null)
            {
                throw new BusinessRuleException(InvalidBuild);
            }

            selections.Add(part.Name, option);
        }

        var configuration = ControllerBuildOptions.ToConfiguration(controller.Type, controller.BasePrice, selections);
        return new ControllerBuildPriceDto(controller.Name, controller.BasePrice + selections.Values.Sum(option => option.Price),
            configuration)
        {
            Controller = controller,
            SelectedOptions = selections.Values.ToArray()
        };
    }
}
