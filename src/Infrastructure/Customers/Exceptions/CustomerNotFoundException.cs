namespace Orders.Infrastructure.Customers.Exceptions;

/// <summary>
/// Исключение, сигнализирующее, что клиент с указанным идентификатором не найден
/// во внешнем сервисе Customers.
/// </summary>
/// <remarks>
/// Бросается <see cref="CustomersClient"/> при получении HTTP 404 от внешнего API.
/// На уровне API маппится в <c>404 Not Found</c>. Содержит идентификатор
/// запрошенного клиента, чтобы вызывающий слой мог использовать его в ответе или логе.
/// </remarks>
public sealed class CustomerNotFoundException : Exception
{
    /// <summary>
    /// Идентификатор клиента, который не был найден.
    /// </summary>
    public Guid CustomerId { get; }

    /// <summary>
    /// Инициализирует новый экземпляр <see cref="CustomerNotFoundException"/>
    /// для указанного идентификатора клиента.
    /// </summary>
    /// <param name="customerId">Идентификатор ненайденного клиента.</param>
    public CustomerNotFoundException(Guid customerId) : base($"Customer with id '{customerId}' was not found.")
    {
        CustomerId = customerId;
    }

    /// <summary>
    /// Инициализирует новый экземпляр <see cref="CustomerNotFoundException"/>
    /// для указанного идентификатора клиента с обёрнутым внутренним исключением.
    /// </summary>
    /// <param name="customerId">Идентификатор ненайденного клиента.</param>
    /// <param name="innerException">Исключение, ставшее причиной текущего.</param>
    public CustomerNotFoundException(Guid customerId, Exception? innerException) : base($"Customer with id '{customerId}' was not found.", innerException)
    {
        CustomerId = customerId;
    }
}