using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Orders.Infrastructure;
using Orders.Models;
using Xunit.Abstractions;

namespace Orders.Tests.Api;

public class PaginationDemoTests : IClassFixture<OrdersApiFactory>
{
    private readonly OrdersApiFactory _factory;
    private readonly ITestOutputHelper _output;

    public PaginationDemoTests(OrdersApiFactory factory, ITestOutputHelper output)
    {
        _factory = factory;
        _output = output;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public async Task GetAll_ReturnsAllOrdersForOwner(int count)
    {
        var ownerId = Guid.NewGuid();

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();

            db.Orders.AddRange(Enumerable.Range(1, count).Select(i => new Order
            {
                Id = Guid.NewGuid(),
                Name = $"Demo order #{i}",
                Status = "Pending",
                Created = DateTime.UtcNow.AddMinutes(-i),
                OwnerId = ownerId
            }));

            await db.SaveChangesAsync();
        }

        using var client = _factory.CreateAuthenticatedClient(ownerId);

        var response = await client.GetAsync("/orders/all");
        var json = await response.Content.ReadAsStringAsync();

        _output.WriteLine($"Seeded orders: {count}");
        _output.WriteLine($"Status: {(int)response.StatusCode}");
        _output.WriteLine($"Response bytes: {Encoding.UTF8.GetByteCount(json)}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(json);
        var items = document.RootElement.EnumerateArray().ToList();
        Assert.Equal(count, items.Count);
    }
}
