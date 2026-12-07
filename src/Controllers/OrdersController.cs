using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orders.DTOs.Customers;
using Orders.DTOs.Mappers;
using Orders.DTOs.Orders;
using Orders.Infrastructure.Auth;
using Orders.Infrastructure.Customers;

namespace Orders.Controllers;

/// <summary>Операции над заказами.</summary>
[ApiController]
[Route("[controller]")]
[Authorize(Policy = "orders.write")]
public class OrdersController : ControllerBase
{
    private readonly IOrdersRepository _orders;
    private readonly ICustomersClient _customersClient;

    public OrdersController(IOrdersRepository orders, ICustomersClient customersClient)
    {
        _orders = orders;
        _customersClient = customersClient;
    }

    /// <summary>Возвращает все заказы.</summary>
    /// <response code="200">Список заказов (возможно пустой).</response>
    [HttpGet("all")]
    [ProducesResponseType(typeof(IEnumerable<OrderDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var currentUserId = User.GetUserId();

        var orders = (await _orders.GetAllAsync(currentUserId, cancellationToken)).Values
            .Select(OrderMappings.ToDto)
            .ToList();

        return Ok(orders);
    }

    /// <summary>Возвращает заказ по идентификатору.</summary>
    /// <response code="200">Заказ найден.</response>
    /// <response code="404">Заказ не найден.</response>
    [HttpGet("by-id/{id}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var currentUserId = User.GetUserId();

        var order = await _orders.GetByIdAsync(currentUserId, id, cancellationToken);

        return order is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, detail: "Order not found.")
            : Ok(OrderMappings.ToDto(order));
    }

    /// <summary>Пакетно обновляет заказы (атомарно).</summary>
    /// <response code="200">Массив обновлённых заказов.</response>
    /// <response code="400">Пустой список.</response>
    /// <response code="404">Хотя бы один заказ не найден (изменения откатываются).</response>
    [HttpPatch]
    [ProducesResponseType(typeof(IEnumerable<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateBatch([FromBody] List<BatchUpdateOrderDto> dtos, CancellationToken cancellationToken)
    {
        var currentUserId = User.GetUserId();

        if (dtos is null || dtos.Count == 0)
            return Problem(
                detail: "At least one order is required.",
                statusCode: StatusCodes.Status400BadRequest);

        var updated = await _orders.UpdateBatchAsync(currentUserId, dtos.Select(d => d.ToEntity()).ToList(), cancellationToken);
        if (updated is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: "One or more orders not found.");


        return Ok(updated.Select(OrderMappings.ToDto));
    }

    /// <summary>Удаляет заказ.</summary>
    /// <response code="204">Заказ удалён.</response>
    /// <response code="404">Заказ не найден.</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var currentUserId = User.GetUserId();

        return await _orders.DeleteAsync(currentUserId, id, cancellationToken)
            ? NoContent()
            : Problem(statusCode: StatusCodes.Status404NotFound, detail: "Order not found.");
    }

    /// <summary>Создаёт заказ.</summary>
    /// <response code="201">Заказ создан; в теле — серверные поля, в заголовке — Location.</response>
    /// <response code="400">Ошибки валидации входных данных.</response>
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateOrderDto dto, CancellationToken cancellationToken)
    {
        var currentUserId = User.GetUserId();

        var order = dto.ToEntity();
        await _orders.InsertAsync(currentUserId, order, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order.ToDto());
    }

    /// <summary>
    /// Возвращает клиента (customer), являющегося владельцем указанного заказа.
    /// </summary>
    /// <remarks>
    /// Заказ ищется с учётом прав текущего пользователя: доступны только
    /// собственные заказы (фильтр по <c>currentUserId</c>). Если заказ не найден
    /// или принадлежит другому пользователю — возвращается 404.
    /// Данные клиента запрашиваются во внешнем сервисе Customers; сам заказ
    /// при этом не модифицируется и не возвращается — только <see cref="CustomerDto"/>.
    /// </remarks>
    /// <param name="id">Идентификатор заказа, для которого запрашивается клиент.</param>
    /// <param name="cancellationToken">Токен отмены запроса.</param>
    /// <response code="200">Клиент найден. Тело ответа — <see cref="CustomerDto"/>.</response>
    /// <response code="404">Заказ не найден (или не принадлежит текущему пользователю) либо клиент не найден во внешнем сервисе.</response>
    /// <response code="502">Внешний сервис Customers вернул некорректный ответ.</response>
    /// <response code="503">Внешний сервис Customers недоступен (сеть, таймаут).</response>
    [HttpGet("by-id/{id:guid}/customer")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetCustomerById(Guid id, CancellationToken cancellationToken)
    {
        var currentUserId = User.GetUserId();
        var order = await _orders.GetByIdAsync(currentUserId, id, cancellationToken);

        if (order is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: "Order not found.");

        var customer = await _customersClient.GetAsync(order.OwnerId, cancellationToken);
        return Ok(customer);
    }

}
