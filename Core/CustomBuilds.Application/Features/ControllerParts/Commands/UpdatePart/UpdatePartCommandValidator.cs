using FluentValidation;

namespace CustomBuilds.Application.Features.ControllerParts.Commands.UpdatePart;

public sealed class UpdatePartCommandValidator : AbstractValidator<UpdatePartCommand>
{
    public UpdatePartCommandValidator()
    {
        RuleFor(x => x.Version).NotEmpty();
        RuleFor(x => x.Option).NotNull();
        When(x => x.Option is not null, () =>
        {
            RuleFor(x => x.Option.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Option.Price).InclusiveBetween(0, 1000000).Must(x => decimal.Round(x, 2) == x);
            RuleFor(x => x.Option.Stock).InclusiveBetween(0, 1000000);
        });
    }
}
