using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// dummy backends
var serverPool = new ServerPool();
serverPool.AddBackend(new Backend(new Uri("http://localhost:8081")));
serverPool.AddBackend(new Backend(new Uri("http://localhost:8082")));
serverPool.AddBackend(new Backend(new Uri("http://localhost:8083")));

// Register background workers
builder.Services.AddSingleton(serverPool);
builder.Services.AddHostedService<HealthCheckService>();

var app = builder.Build();

// Intercept all requests 
app.UseMiddleware<LoadBalancerMiddleware>();

app.Run("http://localhost:8080");