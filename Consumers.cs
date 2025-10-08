using MassTransit;
using System;
using System.Threading.Tasks;
using SagaOrchestrator;

public class ProcessPaymentConsumer : IConsumer<IProcessPayment>
{
    public async Task Consume(ConsumeContext<IProcessPayment> context)
    {
        Console.WriteLine($"[CONSUMER] Recebido comando para processar pagamento do pedido: {context.Message.OrderId}");
        await Task.Delay(200); // Simula processamento
        Console.WriteLine($"[CONSUMER] Pagamento realizado com sucesso para pedido: {context.Message.OrderId}");
        await context.Publish<IPaymentProcessed>(new IPaymentProcessedImpl {
            OrderId = context.Message.OrderId,
            PaymentId = Guid.NewGuid()
        });
    }
}

public class DeliveryConsumer : IConsumer<IScheduleDelivery>
{
    public async Task Consume(ConsumeContext<IScheduleDelivery> context)
    {
        Console.WriteLine($"[CONSUMER] Recebido comando para agendar entrega do pedido: {context.Message.OrderId}");
        await Task.Delay(200); // Simula processamento
        Console.WriteLine($"[CONSUMER] Entrega agendada para pedido: {context.Message.OrderId}");
        // Finaliza saga (poderia publicar um evento de entrega concluída)
        await context.Publish(new OrderCompletedEvent());
    }
}

// Implementação concreta para IPaymentProcessed
public class IPaymentProcessedImpl : IPaymentProcessed
{
    public Guid OrderId { get; set; }
    public Guid PaymentId { get; set; }
}
