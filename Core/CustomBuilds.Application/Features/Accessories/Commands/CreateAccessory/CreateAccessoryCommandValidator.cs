using FluentValidation;

namespace CustomBuilds.Application.Features.Accessories.Commands.CreateAccessory;

public sealed class CreateAccessoryCommandValidator : AbstractValidator<CreateAccessoryCommand>
{
    public CreateAccessoryCommandValidator()
    {
        RuleFor(x => x.Product).NotNull().SetValidator(new AccessoryValuesValidator());
    }
}
