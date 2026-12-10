using System.Collections.ObjectModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Orders.Models;
using Orders.Repositories.Interfaces;

namespace Orders.Tests.Api;

public class ThrowingRepositoryFactory : OrdersApiFactory
{
    protected override void ConfigureTestServices(IServiceCollection services)
    {
        base.ConfigureTestServices(services);
        services.RemoveAll<IOrdersRepository>();
        services.AddScoped<IOrdersRepository, ThrowingOrdersRepository>();
    }
}

internal sealed class ThrowingOrdersRepository : IOrdersRepository
{
    public Task<ReadOnlyDictionary<Guid, Order>> GetAllAsync(Guid ownerId, CancellationToken cancellationToken = default) => throw new InvalidOperationException("boom");

    public Task<Order?> GetByIdAsync(Guid ownerId, Guid id, CancellationToken cancellationToken = default) => throw new InvalidOperationException("boom");

    public Task<bool> InsertAsync(Guid ownerId, Order order, CancellationToken cancellationToken = default) => throw new InvalidOperationException("boom");

    public Task<IReadOnlyCollection<Order>?> UpdateBatchAsync(Guid ownerId, IReadOnlyCollection<Order> orders, CancellationToken cancellationToken = default) => throw new InvalidOperationException("boom");

    public Task<bool> DeleteAsync(Guid ownerId, Guid id, CancellationToken cancellationToken = default) => throw new InvalidOperationException("boom");
}
