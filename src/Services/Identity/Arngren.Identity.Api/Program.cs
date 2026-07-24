using Arngren.BuildingBlocks.Common.Extensions;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Identity.Api.Application;
using Arngren.Identity.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

const string ApiTitle = "Arngren Identity API";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddArngrenServiceDefaults(builder.Configuration, ApiTitle);

builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("IdentityDb")));

builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<UserService>();

// Identity publishes UserRegistered but consumes nothing.
builder.Services.AddArngrenMessaging(builder.Configuration);

var app = builder.Build();

app.UseArngrenServiceDefaults(ApiTitle);

await IdentityDbInitializer.InitialiseAsync(app.Services);

app.Run();
