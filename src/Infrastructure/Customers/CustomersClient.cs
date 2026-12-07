using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Orders.DTOs.Customers;
using Orders.Infrastructure.Customers.Exceptions;

namespace Orders.Infrastructure.Customers;

public class CustomersClient : ICustomersClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CustomersClient> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public CustomersClient(HttpClient httpClient, ILogger<CustomersClient> logger)
    {
        _logger = logger;
        _httpClient = httpClient;
    }

    public async Task<CustomerDto> GetAsync(Guid id, CancellationToken ct)
    {
        var url = $"api/v1/customers/{id}"; // относительный, без ведущего '/'
        var sw = Stopwatch.StartNew();
        HttpResponseMessage? response = null;

        try
        {
            response = await _httpClient.GetAsync(url, ct);
            sw.Stop();

            // 4.8 — 404
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning(
                    "Customer {CustomerId} not found. Status={StatusCode} ElapsedMs={ElapsedMs}",
                    id, (int)response.StatusCode, sw.ElapsedMilliseconds);
                throw new CustomerNotFoundException(id);
            }

            // 4.8 — прочие не-2xx
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Unexpected status for customer {CustomerId}. Status={StatusCode} ElapsedMs={ElapsedMs}",
                    id, (int)response.StatusCode, sw.ElapsedMilliseconds);
                throw new CustomersResponseException(
                    $"Unexpected status code {(int)response.StatusCode}");
            }

            // 4.7 + 4.11 — десериализация
            CustomerDto? dto;
            try
            {
                dto = await response.Content.ReadFromJsonAsync<CustomerDto>(JsonOptions, cancellationToken: ct);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex,
                    "Deserialization failed for customer {CustomerId}. ElapsedMs={ElapsedMs}",
                    id, sw.ElapsedMilliseconds);
                throw new CustomersResponseException("Invalid JSON response", ex);
            }

            if (dto is null)
            {
                _logger.LogError(
                    "Empty body for customer {CustomerId}. ElapsedMs={ElapsedMs}",
                    id, sw.ElapsedMilliseconds);
                throw new CustomersResponseException("Empty response body");
            }

            if (dto.Id != id)
            {
                _logger.LogError(
                    "ID mismatch for customer {CustomerId}, response Id={ResponseId}",
                    id, dto.Id);
                throw new CustomersResponseException(
                    $"Id mismatch: expected {id}, got {dto.Id}");
            }

            _logger.LogInformation(
                "Fetched customer {CustomerId}. Status={StatusCode} ElapsedMs={ElapsedMs}",
                id, (int)response.StatusCode, sw.ElapsedMilliseconds);

            return dto;
        }
        // 4.10 — отмена вызывающим
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            sw.Stop();
            _logger.LogInformation(
                "Request for customer {CustomerId} cancelled by caller. ElapsedMs={ElapsedMs}",
                id, sw.ElapsedMilliseconds);
            throw;
        }
        // 4.10 — таймаут HttpClient (не путать с отменой)
        catch (OperationCanceledException ex)
        {
            sw.Stop();
            _logger.LogError(ex,
                "Timeout for customer {CustomerId}. ElapsedMs={ElapsedMs}",
                id, sw.ElapsedMilliseconds);
            throw new CustomersUnavailableException("Request timed out", ex);
        }
        // 4.9 — сеть/DNS/refused
        catch (HttpRequestException ex)
        {
            sw.Stop();
            _logger.LogError(ex,
                "Network error for customer {CustomerId}. ElapsedMs={ElapsedMs}",
                id, sw.ElapsedMilliseconds);
            throw new CustomersUnavailableException("Service unavailable", ex);
        }
        finally
        {
            response?.Dispose();
        }
    }
}