namespace RedisTokenBucketRateLimiter.RateLimiting;

public sealed class RateLimitingOptions
{
    public double RefillRate { get; set; } = 5.0;
    public double Capacity { get; set; } = 10.0;
    public double CostPerRequest { get; set; } = 1.0;
    public TimeSpan KeyTtl { get; set; } = TimeSpan.FromMinutes(10);
    public int MaxRetries { get; set; } = 6;
    public string KeyPrefix { get; set; } = "rl:";
}