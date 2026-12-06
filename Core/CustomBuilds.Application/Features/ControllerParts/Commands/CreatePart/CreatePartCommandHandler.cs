using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Exceptions;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.ControllerParts.Commands.CreatePart;

public sealed class CreatePartCommandHandler(IControllerRepository controllers, IControllerPartRepository parts)
    : IRequestHandler<CreatePartCommand, PartInventoryDto>
{
    public async Task<PartInventoryDto> Handle(CreatePartCommand request, CancellationToken ct = default)
    {
        var type = await controllers.FindType(request.ControllerId, ct)
            ?? throw new NotFoundException("Controller not found.");
        var name = request.Name.Trim();

        if (await parts.CountAsync(part => part.ControllerType == type && part.Name == name, ct) > 0)
            throw new ConflictException("A part with this name already exists for this controller.");

        var key = $"{(int)type}:{name}";
        var part = new ControllerPart(type, key, [], request.Side, request.DisplayOrder);
        parts.Add(part);

        return new(part.Id, key, part.Version, [], part.DisplayOrder, null, part.ControllerSide);
    }
}
