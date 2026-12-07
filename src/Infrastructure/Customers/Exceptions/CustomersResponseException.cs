namespace Orders.Infrastructure.Customers.Exceptions;

/// <summary>
/// Исключение, сигнализирующее, что внешний сервис Customers вернул ответ,
/// не соответствующий ожидаемому контракту: неожиданный HTTP-статус,
/// пустое или некорректное тело, несовпадение идентификатора.
/// </summary>
/// <remarks>
/// Бросается <see cref="CustomersClient"/> в следующих случаях:
/// <list type="bullet">
///   <item><description>получен HTTP-статус вне диапазона 2xx (кроме 404);</description></item>
///   <item><description>тело ответа пустое или десериализуется в <c>null</c>;</description></item>
///   <item><description>идентификатор в ответе не совпадает с запрошенным;</description></item>
///   <item><description>тело не является валидным JSON (<see cref="System.Text.Json.JsonException"/>
///   сохраняется в <see cref="Exception.InnerException"/>).</description></item>
/// </list>
/// На уровне API маппится в <c>502 Bad Gateway</c>.
/// </remarks>
public sealed class CustomersResponseException : Exception
{
    /// <summary>
    /// Инициализирует новый экземпляр <see cref="CustomersResponseException"/>
    /// с указанным сообщением.
    /// </summary>
    /// <param name="message">Сообщение, описывающее нарушение контракта ответа.</param>
    public CustomersResponseException(string message) : base(message) { }

    /// <summary>
    /// Инициализирует новый экземпляр <see cref="CustomersResponseException"/>
    /// с указанным сообщением и обёрнутым внутренним исключением.
    /// </summary>
    /// <param name="message">Сообщение, описывающее нарушение контракта ответа.</param>
    /// <param name="innerException">
    /// Исходное исключение, например <see cref="System.Text.Json.JsonException"/>
    /// при ошибке десериализации.
    /// </param>
    public CustomersResponseException(string message, Exception innerException) : base(message, innerException) { }
}