using Orders.DTOs.Customers;

namespace Orders.Infrastructure.Customers;

public interface ICustomersClient
{
     public Task<CustomerDto> GetAsync(Guid id, CancellationToken ct);
}