using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.Carts;

public sealed record CartQuantityRequest([Range(0, 99)] int Quantity);
