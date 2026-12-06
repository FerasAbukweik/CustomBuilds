using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.ControllerParts;

public sealed record CreatePartRequest(
    Guid ControllerId,
    [Required, MaxLength(150)] string Name,
    [Required, RegularExpression("^(Front|Rear)$")] string Side,
    [Range(0, int.MaxValue)] int DisplayOrder);
