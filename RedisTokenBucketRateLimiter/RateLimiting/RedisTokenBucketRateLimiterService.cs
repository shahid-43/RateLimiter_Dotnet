using StackExchange.Redis;

namespace RedisTokenBucketRateLimiter.RateLimiting;

public sealed class RedisTokenBucketRateLimiterService
{
    private static readonly RedisValue TokensField = "tokens";
    private static readonly RedisValue TsField = "ts";

    private readonly IDatabase _db;
    private readonly RateLimitingOptions _opt;

    public RedisTokenBucketRateLimiterService(
        IConnectionMultiplexer mux,
        RateLimitingOptions opt)
    {
        _db = mux.GetDatabase();
        _opt = opt;
    }

    public async Task<TokenBucketResult> TryConsumeAsync(
        string key,
        double cost,
        CancellationToken ct = default)
    {
        long nowMs = await GetRedisTimeMsAsync();

        for (int i = 0; i < _opt.MaxRetries; i++)
        {
            ct.ThrowIfCancellationRequested();

            var entries = await _db.HashGetAllAsync(key);

            double tokens = _opt.Capacity;
            long ts = nowMs;

            foreach (var e in entries)
            {
                if (e.Name == TokensField)
                    tokens = double.Parse(e.Value!);
                if (e.Name == TsField)
                    ts = long.Parse(e.Value!);
            }

            var elapsedMs = Math.Max(0, nowMs - ts);
            var refill = elapsedMs / 1000.0 * _opt.RefillRate;
            var newTokens = Math.Min(_opt.Capacity, tokens + refill);

            if (newTokens < cost)
            {
                var retryAfter = (int)Math.Ceiling(
                    (cost - newTokens) / _opt.RefillRate);

                return new TokenBucketResult(
                    false,
                    newTokens,
                    _opt.Capacity,
                    retryAfter);
            }

            var tran = _db.CreateTransaction();

            if (entries.Length > 0)
            {
                tran.AddCondition(
                    Condition.HashEqual(key, TokensField, tokens.ToString("R")));
                tran.AddCondition(
                    Condition.HashEqual(key, TsField, ts));
            }
            else
            {
                tran.AddCondition(Condition.KeyNotExists(key));
            }

            _ = tran.HashSetAsync(key, new HashEntry[]
            {
                new(TokensField, (newTokens - cost).ToString("R")),
                new(TsField, nowMs)
            });

            _ = tran.KeyExpireAsync(key, _opt.KeyTtl);

            if (await tran.ExecuteAsync())
            {
                return new TokenBucketResult(
                    true,
                    newTokens - cost,
                    _opt.Capacity,
                    0);
            }

            nowMs = await GetRedisTimeMsAsync();
        }

        return new TokenBucketResult(true, _opt.Capacity, _opt.Capacity, 0);
    }

    private async Task<long> GetRedisTimeMsAsync()
    {
        var res = (RedisResult[])await _db.ExecuteAsync("TIME");
        return (long)res[0] * 1000 + (long)res[1] / 1000;
    }
}