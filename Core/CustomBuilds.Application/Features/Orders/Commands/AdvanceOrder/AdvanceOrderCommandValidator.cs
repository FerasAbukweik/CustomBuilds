using CustomBuilds.Domain.Entities;
using FluentValidation;

namespace CustomBuilds.Application.Features.Orders.Commands.AdvanceOrder;

public sealed class AdvanceOrderCommandValidator : AbstractValidator<AdvanceOrderCommand>
{
    public AdvanceOrderCommandValidator()
    {
        RuleFor(x => x.Stage).IsInEnum().NotEqual(OrderStatus.Placed);
        RuleFor(x => x.Version).NotEmpty();
        RuleFor(x => x.Carrier).MaximumLength(64);
        RuleFor(x => x.TrackingNumber).MaximumLength(100);
    }
}
