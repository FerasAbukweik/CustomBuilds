using CustomBuilds.Application.Features.Accounts.DTOs;

namespace CustomBuilds.Application.Features.Customers.DTOs;

public sealed record CustomerDto(
    Guid Id,
    string Name,
    string Email,
    string Phone,
    string Address,
    DateTimeOffset Joined,
    Guid[] OrderIds,
    decimal Total,
    int ActiveOrders);

internal static class CustomerDtoMappingExtensions
{
    public static CustomerDto ToDto(
        this AccountProfile account,
        string address,
        Guid[] orderIds,
        decimal total = 0,
        int activeOrders = 0)
    {
        return new(account.Id, account.Username, account.Email, account.Phone, address,
            account.Joined, orderIds, total, activeOrders);
    }
}
