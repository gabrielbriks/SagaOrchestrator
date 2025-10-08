using System;
using System.Threading.Tasks;
using MassTransit;
using Automatonymous;
using SagaOrchestrator;

namespace SagaOrchestrator
{
    public class OrderStateMachine : MassTransitStateMachine<OrderState>
    {
        public State? Submitted { get; private set; }
        public State? Paid { get; private set; }
        public State? Completed { get; private set; }

        public Event<IOrderSubmitted>? OrderSubmitted { get; private set; }
        public Event<IPaymentProcessed>? PaymentProcessed { get; private set; }

        public OrderStateMachine()
        {
            InstanceState(x => x.CurrentState);

            Event(() => OrderSubmitted, x =>
            {
                x.CorrelateById(context => context.Message.OrderId);
                x.SelectId(context => context.Message.OrderId);
            });
            Event(() => PaymentProcessed, x => x.CorrelateById(context => context.Message.OrderId));

            Initially(
                When(OrderSubmitted!)
                    .Then(context => {
                        Console.WriteLine($"[SAGA] Pedido recebido: {context.Data.OrderId}");
                        context.Instance.OrderId = context.Data.OrderId;
                    })
                    .TransitionTo(Submitted!)
                    .PublishAsync(context => {
                        Console.WriteLine($"[SAGA] Publicando comando para processar pagamento do pedido: {context.Instance.OrderId}");
                        return Task.FromResult<IProcessPayment>(new ProcessPaymentCommand {
                            OrderId = context.Instance.OrderId
                        });
                    })
            );

            During(Submitted!,
                When(PaymentProcessed!)
                    .Then(context => {
                        Console.WriteLine($"[SAGA] Pagamento processado para pedido: {context.Instance.OrderId}, PaymentId: {context.Data.PaymentId}");
                        context.Instance.PaymentId = context.Data.PaymentId;
                    })
                    .TransitionTo(Paid!)
                    .Then(context => {
                        Console.WriteLine($"[SAGA] Estado do pedido {context.Instance.OrderId} mudou para: Paid");
                    })
                    .PublishAsync(context => {
                        Console.WriteLine($"[SAGA] Publicando comando para agendar entrega do pedido: {context.Instance.OrderId}");
                        return Task.FromResult<IScheduleDelivery>(new ScheduleDeliveryCommand {
                            OrderId = context.Instance.OrderId
                        });
                    })
            );

            // Finalização simplificada
            During(Paid!,
                Ignore(PaymentProcessed!)
            );

            SetCompletedWhenFinalized();
        }
    }

    public interface IOrderSubmitted { Guid OrderId { get; } }
    public class OrderSubmittedCommand : IOrderSubmitted
    {
        public Guid OrderId { get; set; }
    }
    public interface IProcessPayment { Guid OrderId { get; } }
    public interface IPaymentProcessed { Guid OrderId { get; } Guid PaymentId { get; } }
    public interface IScheduleDelivery { Guid OrderId { get; } }

    // Comandos concretos para SendAsync
    public class ProcessPaymentCommand : IProcessPayment
    {
        public Guid OrderId { get; set; }
    }
    public class ScheduleDeliveryCommand : IScheduleDelivery
    {
        public Guid OrderId { get; set; }
    }

    public class OrderCompletedEvent { }
}
