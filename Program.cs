
using MassTransit;
using SagaOrchestrator;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// MassTransit configuration
builder.Services.AddMassTransit(x =>
{
    x.AddSagaStateMachine<OrderStateMachine, OrderState>()
        .InMemoryRepository();
    x.AddConsumer<ProcessPaymentConsumer>();
    x.AddConsumer<DeliveryConsumer>();

    x.UsingInMemory((context, cfg) =>
    {
        cfg.ConfigureEndpoints(context);
    });
});

// Garante que o bus seja iniciado com o host da aplicação
builder.Services.AddMassTransitHostedService();

var app = builder.Build();

app.MapControllers();

app.Run();
