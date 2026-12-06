using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.Orders;

public sealed record CheckoutRequest(
    [Required, StringLength(300)] string Address,
    bool Express);
