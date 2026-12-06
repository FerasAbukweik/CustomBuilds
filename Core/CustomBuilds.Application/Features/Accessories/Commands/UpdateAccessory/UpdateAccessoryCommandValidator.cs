using FluentValidation;

namespace CustomBuilds.Application.Features.Accessories.Commands.UpdateAccessory;

public sealed class UpdateAccessoryCommandValidator : AbstractValidator<UpdateAccessoryCommand>
{
    public UpdateAccessoryCommandValidator()
    {
        RuleFor(x => x.Product).NotNull().SetValidator(new AccessoryValuesValidator());
        RuleFor(x => x.Version).NotEmpty();
    }
}
