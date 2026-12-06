using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Features.Customers.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Customers.Queries.ListCustomers;

public sealed record ListCustomersQuery(ILazyRequest Page) : IRequest<LazyResponseDTO<CustomerDto>>;
