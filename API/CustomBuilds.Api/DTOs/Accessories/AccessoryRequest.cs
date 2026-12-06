using CustomBuilds.Api.Validation;
using CustomBuilds.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.Accessories;

public sealed record AccessoryRequest(
    [EnumDataType(typeof(ControllerType))] ControllerType Platform,
    string Name,
    string Category,
    decimal Price,
    string? Description,
    [ImageSize] IFormFile? Image,
    bool RemoveImage);
