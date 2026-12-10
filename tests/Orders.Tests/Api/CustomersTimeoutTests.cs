using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Orders.DTOs.Orders;
using Orders.Infrastructure.Customers;

namespace Orders.Tests.Api;

public class CustomersTimeoutTests : IClassFixture<CustomersTimeoutFactory>
{
    private readonly CustomersTimeoutFactory _factory;
    private readonly HttpClient _client;

    public CustomersTimeoutTests(CustomersTimeoutFactory factory)
    {
        _factory = factory;
        _client = factory.CreateAuthenticatedClient();
    }

    [Fact]
    public async Task GetCustomerById_WhenCustomersTimesOut_Returns503()
    {
        var created = await CreateOrderAsync("Owned", "new");

        var response = await _client.GetAsync($"/orders/by-id/{created.Id}/customer");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Customer service is unavailable.", problem!.Detail);
    }

    private async Task<OrderDto> CreateOrderAsync(string name, string status)
    {
        var response = await _client.PostAsJsonAsync("/orders", new { name, status });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderDto>())!;
    }
}

public sealed class CustomersTimeoutFactory : OrdersApiFactory
{
    protected override void ConfigureTestServices(IServiceCollection services)
    {
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
        {
            options.HttpMessageHandlerBuilderActions.Add(builder =>
                builder.PrimaryHandler = new DelayedHttpMessageHandler(TimeSpan.FromSeconds(5)));
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Services:Customers:TimeoutSeconds", "1");
    }
}

internal sealed class DelayedHttpMessageHandler : HttpMessageHandler
{
    private readonly TimeSpan _delay;

    public DelayedHttpMessageHandler(TimeSpan delay)
    {
        _delay = delay;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await Task.Delay(_delay, cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.OK);
    }
}
