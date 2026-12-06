using FluentValidation;

namespace CustomBuilds.Application.Features.Accessories.Commands;

public sealed class AccessoryValuesValidator : AbstractValidator<AccessoryValues>
{
    public AccessoryValuesValidator()
    {
        RuleFor(x => x.ControllerType).IsInEnum();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Price).InclusiveBetween(0, 1000000)
            .Must(price => decimal.Round(price, 2) == price);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
