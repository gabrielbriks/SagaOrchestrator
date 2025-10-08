# Saga Orchestration Simplificado com MassTransit (.NET)

Projeto simples para explorar os conceitos de SAGA e sua utilização com Orquestração

## O que é uma Saga?

Uma **Saga** é um padrão de arquitetura usado para coordenar transações distribuídas em sistemas de microsserviços. Em vez de uma transação única e atômica, a Saga divide o processo em várias etapas menores, cada uma com sua própria lógica de sucesso e compensação (rollback).

- **Exemplo simples:**
  - Você faz um pedido online.
  - O sistema tenta processar o pagamento.
  - Se o pagamento der certo, agenda a entrega.
  - Se o pagamento falhar, cancela o pedido.

Cada etapa pode ser feita por um serviço diferente, e a Saga garante que tudo aconteça na ordem certa, ou que seja "desfeito" se algo der errado.

## O que é Orquestração de Saga?

Existem duas formas principais de implementar Sagas:
- **Orquestração:** Um serviço central (o orquestrador) controla todo o fluxo, dizendo para cada serviço o que fazer.
- **Coreografia:** Cada serviço reage a eventos e toma decisões sozinho, sem um "chefe" central.

Neste projeto, usamos **Orquestração**: um orquestrador central (a State Machine) decide o que acontece a cada etapa.

## Como funciona neste projeto

- **MassTransit:** Biblioteca que facilita a comunicação entre serviços e a implementação de Sagas no .NET.
- **Automatonymous:** Biblioteca usada pelo MassTransit para criar máquinas de estado (State Machines) de forma simples.


### Fluxo básico implementado
1. **Pedido é criado** (`OrderSubmitted`)
2. O orquestrador envia comando para processar pagamento (`ProcessPayment`)
3. Se o pagamento for aprovado (`PaymentProcessed`), agenda a entrega (`ScheduleDelivery`)
4. Se o pagamento falhar, cancela o pedido

Tudo isso é feito de forma assíncrona, simulando como seria em um ambiente de microsserviços.

**Importante:**
Para que a saga funcione corretamente, sempre publique eventos usando classes concretas que implementam a interface do evento, e não tipos anônimos. Exemplo:

```csharp
// ERRADO (não será roteado para a saga):
await _publishEndpoint.Publish<IOrderSubmitted>(new { OrderId = orderId });

// CERTO:
await _publishEndpoint.Publish<IOrderSubmitted>(new OrderSubmittedCommand { OrderId = orderId });
```
Assim, o MassTransit consegue correlacionar e entregar o evento para a saga corretamente.

## Principais arquivos
- `OrderState.cs`: Guarda o estado atual de cada pedido na saga.
- `OrderStateMachine.cs`: Define o fluxo da saga (quem faz o quê e quando).
- `Consumers.cs`: Simula os serviços de pagamento e entrega.
- `OrderController.cs`: Endpoint WebAPI para criar um novo pedido e iniciar a saga.
- `Program.cs`: Configura o MassTransit e a WebAPI.

## Como testar
1. Rode o projeto (`dotnet run`)
2. Faça um POST para `/api/order` (pode usar Postman, HTTPie, Insomnia etc.)
3. Veja no console o fluxo da saga acontecendo.

## Conceitos importantes
- **State Machine:** Uma máquina de estados controla em que etapa do processo cada pedido está.
- **Eventos:** Mensagens que indicam que algo aconteceu (ex: pagamento aprovado).
- **Comandos:** Mensagens que pedem para um serviço fazer algo (ex: processar pagamento).
- **Compensação:** Se algo falhar, a saga pode "desfazer" etapas anteriores (ex: cancelar pedido).

## Por que usar Saga?
- Garante consistência entre vários serviços
- Permite lidar com falhas de forma controlada
- Facilita a manutenção e evolução do sistema

---

_Este projeto é um ponto de partida simples. O importante é entender o fluxo e como a orquestração centraliza o controle das etapas._


### Melhorias Futuras 
- Adicionar persistência
- Logs
- Tratamento de erros
