using MassTransit;
using System;

using Automatonymous;
namespace SagaOrchestrator
{
    public class OrderState : SagaStateMachineInstance
    {
        public Guid CorrelationId { get; set; }
        public string? CurrentState { get; set; }
        public Guid OrderId { get; set; }
        public Guid? PaymentId { get; set; }
        public Guid? DeliveryId { get; set; }
    }
}
