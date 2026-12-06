using CustomBuilds.Domain.Entities;
using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Application.Features.ControllerParts;

public static class ControllerBuildOptions
{
    public static ControllerConfiguration ToConfiguration(
        ControllerType platform,
        decimal basePrice,
        IReadOnlyDictionary<string, PartOption> selections)
    {
        var purchased = ActiveSelections(selections)
            .Select(pair => new PurchasedOption(pair.Key, pair.Value.Id, pair.Value.Name, pair.Value.Price))
            .ToArray();

        return new ControllerConfiguration(platform, basePrice, purchased);
    }

    public static bool HasStock(CartItem item)
    {
        return item.Accessory?.Enabled ?? HasStock(item.Design!.PartOptions, item.Quantity);
    }

    public static bool HasStock(
        IEnumerable<PartOption> options,
        int quantity)
    {
        var selections = options.ToDictionary(option => option.Part.Name);
        return ActiveSelections(selections).All(pair => pair.Value.Visible && pair.Value.Stock >= quantity);
    }

    private static IEnumerable<KeyValuePair<string, PartOption>> ActiveSelections(
        IReadOnlyDictionary<string, PartOption> selections)
    {
        foreach (var selection in selections)
        {
            if (IsAvailable(selection.Key, key => selections.GetValueOrDefault(key)?.Position))
            {
                yield return selection;
            }
            else if (selection.Value.Position != 0)
            {
                throw new BusinessRuleException("A selected controller option requires another part.");
            }
        }
    }

    public static bool IsAvailable(
        string part,
        Func<string, int?> position)
    {
        // Match the builder's dependent parts when pricing an order on the server.
        return part switch
        {
            "Thumbstick base" => position("Left thumbstick") > 0
                || position("Right thumbstick") > 0,
            "Left thumbstick base" => position("Left thumbstick") > 0,
            "Right thumbstick base" => position("Right thumbstick") > 0,
            "Upper left paddle" or "Lower left paddle" or "Upper right paddle" or "Lower right paddle"
                => position("Rear paddles") == 1,
            _ => true
        };
    }
}
