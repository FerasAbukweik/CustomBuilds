using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Designs.DTOs;

public sealed record DesignPublishData(Guid ControllerId, int PartCount, PartOption[] Options, decimal BasePrice, int? LastPosition);
