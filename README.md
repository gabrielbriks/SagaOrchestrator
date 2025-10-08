# Saga Orchestration com MassTransit (.NET)

Projeto didático e direto ao ponto para aprender o padrão Saga com abordagem de Orquestração usando MassTransit + Automatonymous no .NET. Serve tanto para quem está começando quanto para referência rápida.

## O que é uma Saga?

Uma **Saga** coordena uma transação longa dividida em várias etapas distribuídas. Em vez de travar tudo numa transação única, cada etapa executa de forma independente e, se algo falhar, executamos ações de compensação (um "rollback lógico").

- **Exemplo mental:**
  - Você faz um pedido.
  - Processa pagamento.
  - Se aprovado, agenda entrega.
  - Se falhar, cancela o pedido.

## Orquestração vs. Coreografia

- **Orquestração:** um orquestrador central controla o fluxo (este projeto).
- **Coreografia:** cada serviço reage a eventos e toma decisões sem um "chefe".

## Stack usada

- **MassTransit:** mensageria e implementação de Sagas.
- **Automatonymous:** máquina de estados (state machine) para modelar o fluxo.
- Transporte InMemory (simples para estudo). Fácil trocar por RabbitMQ ou outra abordagem.

## Entendendo o fluxo da Saga neste projeto

Visão geral do ciclo de vida de um pedido e onde isso acontece no código:

1) Pedido é enviado (API publica evento)
```12:22:OrderController.cs
    await _publishEndpoint.Publish<IOrderSubmitted>(new OrderSubmittedCommand { OrderId = orderId });
```
2) Orquestrador inicia a saga e transiciona para Submitted
```20:38:OrderStateMachine.cs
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
```
3) Consumer de pagamento processa e publica evento de sucesso
```6:17:Consumers.cs
public class ProcessPaymentConsumer : IConsumer<IProcessPayment>
{
    public async Task Consume(ConsumeContext<IProcessPayment> context)
    {
        Console.WriteLine($"[CONSUMER] Recebido comando para processar pagamento do pedido: {context.Message.OrderId}");
        await Task.Delay(200);
        Console.WriteLine($"[CONSUMER] Pagamento realizado com sucesso para pedido: {context.Message.OrderId}");
        await context.Publish<IPaymentProcessed>(new IPaymentProcessedImpl {
            OrderId = context.Message.OrderId,
            PaymentId = Guid.NewGuid()
        });
    }
}
```
4) Orquestrador recebe `PaymentProcessed`, vai para Paid e publica agendamento de entrega
```40:56:OrderStateMachine.cs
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
```
5) Consumer de entrega agenda e publica conclusão (opcional)
```20:29:Consumers.cs
public class DeliveryConsumer : IConsumer<IScheduleDelivery>
{
    public async Task Consume(ConsumeContext<IScheduleDelivery> context)
    {
        Console.WriteLine($"[CONSUMER] Recebido comando para agendar entrega do pedido: {context.Message.OrderId}");
        await Task.Delay(200);
        Console.WriteLine($"[CONSUMER] Entrega agendada para pedido: {context.Message.OrderId}");
        await context.Publish(new OrderCompletedEvent());
    }
}
```

Correlacionamos a saga por `OrderId` e, para facilitar, usamos o próprio `OrderId` como `CorrelationId`:
```20:24:OrderStateMachine.cs
            Event(() => OrderSubmitted, x =>
            {
                x.CorrelateById(context => context.Message.OrderId);
                x.SelectId(context => context.Message.OrderId);
            });
```

## Como rodar

1) Iniciar a API
- `dotnet run`

2) Disparar o fluxo
- `POST http://localhost:6000/api/order`

3) Ver logs esperados (ordem aproximada)
- [SAGA] Pedido recebido: {OrderId}
- [SAGA] Publicando comando para processar pagamento do pedido: {OrderId}
- [CONSUMER] Recebido comando para processar pagamento do pedido: {OrderId}
- [CONSUMER] Pagamento realizado com sucesso para pedido: {OrderId}
- [SAGA] Pagamento processado para pedido: {OrderId}, PaymentId: {PaymentId}
- [SAGA] Estado do pedido {OrderId} mudou para: Paid
- [SAGA] Publicando comando para agendar entrega do pedido: {OrderId}
- [CONSUMER] Recebido comando para agendar entrega do pedido: {OrderId}
- [CONSUMER] Entrega agendada para pedido: {OrderId}

## Pontos de atenção (para não cair em armadilhas)

- Publique sempre eventos/comandos com classes concretas que implementam a interface, nunca tipos anônimos:
```43:48:README.md
// ERRADO
await _publishEndpoint.Publish<IOrderSubmitted>(new { OrderId = orderId });
// CERTO
await _publishEndpoint.Publish<IOrderSubmitted>(new OrderSubmittedCommand { OrderId = orderId });
```
- Garanta que o bus do MassTransit está inicializado junto do host web:
```9:21:Program.cs
builder.Services.AddMassTransit(x =>
{
    x.AddSagaStateMachine<OrderStateMachine, OrderState>()
        .InMemoryRepository();
    x.AddConsumer<ProcessPaymentConsumer>();
    x.AddConsumer<DeliveryConsumer>();
    x.UsingInMemory((context, cfg) => { cfg.ConfigureEndpoints(context); });
});
builder.Services.AddMassTransitHostedService();
```
- Use `Publish` em vez de `Send` enquanto estiver estudando com InMemory, para reduzir acoplamento e evitar filas nomeadas.

## Estrutura (arquivos principais)

- `OrderState.cs`: estado da saga (CurrentState, OrderId, PaymentId, ...)
- `OrderStateMachine.cs`: regras do fluxo e transições de estado
- `Consumers.cs`: simulações de pagamento e entrega
- `OrderController.cs`: endpoint para iniciar o pedido
- `Program.cs`: configuração MassTransit + WebAPI

## Próximos passos

- Persistir o estado da saga (EF Core + Outbox)
- Observabilidade (ILogger, Serilog, OpenTelemetry)
- Tratamento de erros e compensações reais
- Trocar InMemory por RabbitMQ para filas reais

---

Este repositório é focado em clareza e aprendizado rápido do padrão Saga por Orquestração. Fique à vontade para abrir issues/sugestões.
