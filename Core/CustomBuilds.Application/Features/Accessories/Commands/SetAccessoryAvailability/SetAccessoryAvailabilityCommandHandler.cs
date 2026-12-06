using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Exceptions;

namespace CustomBuilds.Application.Features.Accessories.Commands.SetAccessoryAvailability;

public sealed class SetAccessoryAvailabilityCommandHandler(IAccessoryRepository repository)
    : IRequestHandler<SetAccessoryAvailabilityCommand, Guid>
{
    public async Task<Guid> Handle(
        SetAccessoryAvailabilityCommand request,
        CancellationToken ct = default)
    {
        var item = await repository.Find(request.Id, ct) ?? throw new NotFoundException("Accessory not found.");
        if (item.Version != request.Version)
            throw new ConflictException("Reload the accessory before editing.");

        item.SetAvailability(request.Enabled);
        return item.Version;
    }
}
