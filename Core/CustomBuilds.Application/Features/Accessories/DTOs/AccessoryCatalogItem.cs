using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Accessories.DTOs;

public sealed record AccessoryCatalogItem(Accessory Accessory, int InCartQty);
