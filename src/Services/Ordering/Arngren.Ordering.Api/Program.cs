using Arngren.BuildingBlocks.Common.Extensions;
using Arngren.BuildingBlocks.Contracts.Events;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Ordering.Api.Application;
using Arngren.Ordering.Api.Infrastructure;
using Arngren.Ordering.Api.IntegrationEvents;
using Microsoft.EntityFrameworkCore;

const string ApiTitle = "Arngren Ordering API";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddArngrenServiceDefaults(builder.Configuration, ApiTitle);

builder.Services.AddDbContext<OrderingDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("OrderingDb")));

builder.Services.AddScoped<OrderService>();

// Typed client for the one synchronous dependency Ordering has.
builder.Services.AddHttpClient<CatalogClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Catalog"] ?? "http://localhost:5002/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Ordering both publishes (OrderPlaced) and consumes (the Inventory replies).
builder.Services.AddArngrenMessaging(builder.Configuration, messaging => messaging
    .Subscribe<StockReservedIntegrationEvent, StockReservedHandler>()
    .Subscribe<StockReservationFailedIntegrationEvent, StockReservationFailedHandler>());

var app = builder.Build();

app.UseArngrenServiceDefaults(ApiTitle);

await OrderingDbInitializer.InitialiseAsync(app.Services);

app.Run();
