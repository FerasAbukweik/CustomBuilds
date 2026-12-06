using CustomBuilds.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.Carts;

public sealed record AddCartItemRequest(
    [EnumDataType(typeof(ControllerType))] ControllerType? Platform,
    [MaxLength(100)] Guid[]? SelectedPartIds,
    Guid? AccessoryId,
    [Range(1, 99)] int Quantity);
