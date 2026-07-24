using Arngren.BuildingBlocks.Common.Extensions;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Catalog.Api.Application;
using Arngren.Catalog.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

const string ApiTitle = "Arngren Catalog API";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddArngrenServiceDefaults(builder.Configuration, ApiTitle);

builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("CatalogDb")));

builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CategoryService>();

// Catalog is a pure publisher: it announces product changes and never blocks on consumers.
builder.Services.AddArngrenMessaging(builder.Configuration);

var app = builder.Build();

app.UseArngrenServiceDefaults(ApiTitle);

await CatalogDbInitializer.InitialiseAsync(app.Services);

app.Run();
