using Orders.DTOs.Customers;
using Orders.Infrastructure.Customers;

namespace Orders.Tests.Api;

public sealed class FakeCustomersClient : ICustomersClient
{
    public Func<Guid, CancellationToken, Task<CustomerDto>> Handler { get; set; } =
        (id, _) => Task.FromResult(new CustomerDto { Id = id, Name = "Test", Email = "test@example.test", Created = DateTime.UtcNow });

    public Guid? LastRequestedCustomerId { get; private set; }
    public int CallCount { get; private set; }

    public void Reset()
    {
        Handler = (id, _) => Task.FromResult(new CustomerDto { Id = id, Name = "Test", Email = "test@example.test", Created = DateTime.UtcNow });
        LastRequestedCustomerId = null;
        CallCount = 0;
    }

    public Task<CustomerDto> GetAsync(Guid id, CancellationToken ct)
    {
        LastRequestedCustomerId = id;
        CallCount++;
        return Handler(id, ct);
    }
}
