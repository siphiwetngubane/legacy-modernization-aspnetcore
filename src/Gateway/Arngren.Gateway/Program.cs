using Arngren.BuildingBlocks.Common.Extensions;
using Arngren.BuildingBlocks.Common.Middleware;

var builder = WebApplication.CreateBuilder(args);

// The gateway is the single ingress point: it terminates client traffic, validates the
// bearer token once, applies the edge rate limit and fans out to the domain services.
builder.Services.AddArngrenAuthentication(builder.Configuration);
builder.Services.AddArngrenRateLimiting(builder.Configuration);
builder.Services.AddHealthChecks();

builder.Services.AddCors(options => options.AddPolicy(ServiceDefaults.CorsPolicy, policy =>
    policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors(ServiceDefaults.CorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapReverseProxy();

app.Run();
