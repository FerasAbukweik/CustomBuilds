using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.ControllerParts;

public sealed record EditControllerPriceRequest(
    [Required, Range(typeof(decimal), "0", "9999999999.99")] decimal? BasePrice,
    Guid Version);
