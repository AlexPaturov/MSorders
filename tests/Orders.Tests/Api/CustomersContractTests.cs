using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Orders.DTOs.Orders;

namespace Orders.Tests.Api;

public class CustomersContractTests : IClassFixture<CustomersUnexpectedStatusFactory>
{
    private readonly CustomersUnexpectedStatusFactory _unexpectedStatusFactory;

    public CustomersContractTests(CustomersUnexpectedStatusFactory unexpectedStatusFactory)
    {
        _unexpectedStatusFactory = unexpectedStatusFactory;
    }

    [Fact]
    public async Task GetCustomerById_WhenCustomersReturnsUnexpectedStatus_Returns502()
    {
        using var client = _unexpectedStatusFactory.CreateAuthenticatedClient();
        var created = await CreateOrderAsync(client, "Owned", "new");

        var response = await client.GetAsync($"/orders/by-id/{created.Id}/customer");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Customer service returned an invalid response.", problem!.Detail);
    }

    [Fact]
    public async Task GetCustomerById_WhenCustomersReturnsInvalidJson_Returns502()
    {
        await using var factory = new CustomersInvalidJsonFactory();
        await factory.InitializeAsync();
        using var client = factory.CreateAuthenticatedClient();
        var created = await CreateOrderAsync(client, "Owned", "new");

        var response = await client.GetAsync($"/orders/by-id/{created.Id}/customer");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Customer service returned an invalid response.", problem!.Detail);
    }

    private static async Task<OrderDto> CreateOrderAsync(HttpClient client, string name, string status)
    {
        var response = await client.PostAsJsonAsync("/orders", new { name, status });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderDto>())!;
    }
}

public sealed class CustomersUnexpectedStatusFactory : OrdersApiFactory
{
    protected override void ConfigureTestServices(IServiceCollection services)
    {
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
        {
            options.HttpMessageHandlerBuilderActions.Add(builder =>
                builder.PrimaryHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)));
        });
    }
}

public sealed class CustomersInvalidJsonFactory : OrdersApiFactory
{
    protected override void ConfigureTestServices(IServiceCollection services)
    {
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
        {
            options.HttpMessageHandlerBuilderActions.Add(builder =>
                builder.PrimaryHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{not-json", Encoding.UTF8, "application/json")
                }));
        });
    }
}

internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responseFactory;

    public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
    {
        _responseFactory = responseFactory;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return Task.FromResult(_responseFactory(request));
    }
}
