using Arngren.BuildingBlocks.Common.Extensions;
using Arngren.BuildingBlocks.Contracts.Events;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Inventory.Api.Application;
using Arngren.Inventory.Api.Infrastructure;
using Arngren.Inventory.Api.IntegrationEvents;
using Microsoft.EntityFrameworkCore;

const string ApiTitle = "Arngren Inventory API";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddArngrenServiceDefaults(builder.Configuration, ApiTitle);

builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("InventoryDb")));

builder.Services.AddScoped<InventoryService>();

// Inventory is the busiest consumer in the platform.
builder.Services.AddArngrenMessaging(builder.Configuration, messaging => messaging
    .Subscribe<ProductCreatedIntegrationEvent, ProductCreatedHandler>()
    .Subscribe<OrderPlacedIntegrationEvent, OrderPlacedHandler>()
    .Subscribe<OrderCancelledIntegrationEvent, OrderCancelledHandler>());

var app = builder.Build();

app.UseArngrenServiceDefaults(ApiTitle);

await InventoryDbInitializer.InitialiseAsync(app.Services);

app.Run();
