namespace Orders.Infrastructure.Customers.Exceptions;

/// <summary>
/// Исключение, сигнализирующее, что внешний сервис Customers недоступен:
/// сетевая ошибка, отказ соединения, ошибка DNS или истёкший таймаут HTTP-запроса.
/// </summary>
/// <remarks>
/// Бросается <see cref="CustomersClient"/> при <see cref="System.Net.Http.HttpRequestException"/>
/// или при <see cref="OperationCanceledException"/>, вызванном таймаутом
/// <see cref="System.Net.Http.HttpClient"/> (а не отменой вызывающим кодом).
/// На уровне API маппится в <c>503 Service Unavailable</c>.
/// Исходное исключение сохраняется в <see cref="Exception.InnerException"/>
/// для диагностики.
/// </remarks>
public sealed class CustomersUnavailableException : Exception
{
    /// <summary>
    /// Инициализирует новый экземпляр <see cref="CustomersUnavailableException"/>
    /// с указанным сообщением.
    /// </summary>
    /// <param name="message">Сообщение, описывающее причину недоступности.</param>
    public CustomersUnavailableException(string message) : base(message) { }

    /// <summary>
    /// Инициализирует новый экземпляр <see cref="CustomersUnavailableException"/>
    /// с указанным сообщением и обёрнутым внутренним исключением.
    /// </summary>
    /// <param name="message">Сообщение, описывающее причину недоступности.</param>
    /// <param name="innerException">
    /// Исходное исключение (<see cref="System.Net.Http.HttpRequestException"/>
    /// или <see cref="OperationCanceledException"/> при таймауте).
    /// </param>
    public CustomersUnavailableException(string message, Exception innerException) : base(message, innerException) { }
}