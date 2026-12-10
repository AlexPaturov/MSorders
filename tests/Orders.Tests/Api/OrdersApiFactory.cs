using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Orders.Infrastructure.Customers;
using Testcontainers.PostgreSql;

namespace Orders.Tests.Api;

public class OrdersApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("orders_tests")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public FakeCustomersClient CustomersClient { get; } = new();

    public async Task InitializeAsync() => await _postgres.StartAsync();

    protected virtual void ConfigureTestServices(IServiceCollection services)
    {
        services.RemoveAll<ICustomersClient>();
        services.AddSingleton<ICustomersClient>(CustomersClient);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Databases:ActiveDatabase", "Postgres");
        builder.UseSetting("Databases:Postgres:ConnectionString", _postgres.GetConnectionString());
        builder.UseSetting("Auth:Jwt:SigningKey", TestJwt.SigningKey);
        builder.UseSetting("Auth:Jwt:Issuer", TestJwt.Issuer);
        builder.UseSetting("Auth:Jwt:Audience", TestJwt.Audience);
        builder.UseSetting("Services:Customers:BaseUrl", "http://customers.test");
        builder.UseSetting("Services:Customers:TimeoutSeconds", "2");
        builder.ConfigureServices(ConfigureTestServices);
    }

    public HttpClient CreateClientWithToken(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public HttpClient CreateAuthenticatedClient(Guid? userId = null) =>
        CreateClientWithToken(TestJwt.CreateToken(userId));

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
