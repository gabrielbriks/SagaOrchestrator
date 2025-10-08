
using MassTransit;
using Microsoft.AspNetCore.Mvc;
using SagaOrchestrator;

[ApiController]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly IPublishEndpoint _publishEndpoint;
    public OrderController(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    [HttpPost]
    public async Task<IActionResult> SubmitOrder()
    {
        var orderId = Guid.NewGuid();

        // Publica o evento de pedido submetido
        await _publishEndpoint.Publish<IOrderSubmitted>(new OrderSubmittedCommand { OrderId = orderId });
        
        return Ok(new { OrderId = orderId });
    }
}
