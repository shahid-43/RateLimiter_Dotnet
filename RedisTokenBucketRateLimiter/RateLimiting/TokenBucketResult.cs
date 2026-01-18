namespace RedisTokenBucketRateLimiter.RateLimiting;

public sealed record TokenBucketResult(
    bool Allowed,
    double RemainingTokens,
    double Capacity,
    int RetryAfterSeconds
);