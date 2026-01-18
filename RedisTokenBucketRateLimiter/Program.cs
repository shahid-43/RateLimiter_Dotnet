using Microsoft.Extensions.Options;
using StackExchange.Redis;
using RedisTokenBucketRateLimiter.RateLimiting;
using RedisTokenBucketRateLimiter.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RateLimitingOptions>(
    builder.Configuration.GetSection("RateLimiting"));

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
{
    var cs = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    return ConnectionMultiplexer.Connect(cs);
});

// ✅ IMPORTANT: Use the renamed class
builder.Services.AddSingleton<RedisTokenBucketRateLimiterService>(sp =>
{
    var mux = sp.GetRequiredService<IConnectionMultiplexer>();
    var opt = sp.GetRequiredService<IOptions<RateLimitingOptions>>().Value;
    return new RedisTokenBucketRateLimiterService(mux, opt);
});

builder.Services.AddTransient<RateLimitingMiddleware>();
builder.Services.AddControllers();

var app = builder.Build();

app.UseMiddleware<RateLimitingMiddleware>();
app.MapControllers();
app.MapGet("/ping", () => Results.Ok("pong"));

app.Run();