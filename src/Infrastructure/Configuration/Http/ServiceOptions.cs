namespace Orders.Infrastructure.Configuration.Http;

public class ServiceOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; }
}