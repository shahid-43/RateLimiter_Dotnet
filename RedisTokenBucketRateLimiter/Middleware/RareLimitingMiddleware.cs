using Microsoft.Extensions.Options;
using RedisTokenBucketRateLimiter.RateLimiting;

namespace RedisTokenBucketRateLimiter.Middleware;

public sealed class RateLimitingMiddleware : IMiddleware
{
    private readonly RedisTokenBucketRateLimiterService _limiter;
    private readonly RateLimitingOptions _opt;

    public RateLimitingMiddleware(
        RedisTokenBucketRateLimiterService limiter,
        IOptions<RateLimitingOptions> opt)
    {
        _limiter = limiter;
        _opt = opt.Value;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var client =
            context.User?.Identity?.IsAuthenticated == true
                ? context.User.Identity!.Name!
                : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var route = context.Request.Path.Value ?? "/";
        var key = $"{_opt.KeyPrefix}{client}:{route}";

        var result = await _limiter.TryConsumeAsync(
            key,
            _opt.CostPerRequest,
            context.RequestAborted);

        context.Response.Headers["X-RateLimit-Limit"] = result.Capacity.ToString("R");
        context.Response.Headers["X-RateLimit-Remaining"] = Math.Max(0, result.RemainingTokens).ToString("R");

        if (!result.Allowed)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = result.RetryAfterSeconds.ToString();
            await context.Response.WriteAsync("Too Many Requests");
            return;
        }

        await next(context);
    }
}