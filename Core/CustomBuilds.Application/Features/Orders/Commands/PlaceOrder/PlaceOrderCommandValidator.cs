using FluentValidation;

namespace CustomBuilds.Application.Features.Orders.Commands.PlaceOrder;

public sealed class PlaceOrderCommandValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderCommandValidator()
    {
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Items).NotEmpty().Must(items => items is { Length: <= 50 });
        RuleForEach(x => x.Items).NotNull().ChildRules(item =>
        {
            item.RuleFor(x => x.Item.Quantity).InclusiveBetween(1, 99);
            item.RuleFor(line => line).Must(line => (line.Item.Accessory is null) != (line.Item.Design is null))
                .WithMessage("Choose a design or an accessory.");
        });
    }
}
