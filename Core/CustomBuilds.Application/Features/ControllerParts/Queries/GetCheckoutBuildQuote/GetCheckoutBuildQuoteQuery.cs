using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.GetCheckoutBuildQuote;

public sealed record GetCheckoutBuildQuoteQuery(
    ControllerType ControllerType,
    Guid[] PartOptionIds)
    : IRequest<ControllerBuildPriceDto>;
