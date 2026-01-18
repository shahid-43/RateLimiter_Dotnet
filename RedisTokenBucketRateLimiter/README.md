# Redis Token Bucket Rate Limiter (ASP.NET Core + Redis)

A distributed **token-bucket** rate limiter implemented as **ASP.NET Core middleware**, using **Redis** for shared state across instances.
Concurrency safety is achieved via **optimistic concurrency** (WATCH/MULTI/EXEC semantics) using **StackExchange.Redis transactions + conditions** (no Lua scripts).

## Features
- Token-bucket algorithm (burst + steady refill)
- Redis-backed distributed state (`Hash` per client/route bucket)
- Optimistic concurrency control (transaction conditions + retries)
- Returns **HTTP 429** with `Retry-After`
- Adds rate limit headers: `X-RateLimit-Limit`, `X-RateLimit-Remaining`
- Docker-based local Redis setup

## Tech Stack
- C#, .NET 8, ASP.NET Core (Middleware)
- Redis
- StackExchange.Redis
- Docker / Docker Compose
- (Optional) xUnit / NUnit

## Project Structure

```
RedisTokenBucketRateLimiter/
├── Program.cs
├── appsettings.json
├── RedisTokenBucketRateLimiter.csproj
├── Controllers/
│   └── TestController.cs
├── Middleware/
│   └── RateLimitingMiddleware.cs
└── RateLimiting/
    ├── RedisTokenBucketRateLimiterService.cs
    ├── RateLimitingOptions.cs
    └── TokenBucketResult.cs
```

## Prerequisites
- .NET SDK 8+
- Docker
- (Optional) redis-cli

## Quick Start

### Start Redis
```bash
docker run -d --name redis -p 6379:6379 redis:7
```

### Run the API
```bash
dotnet restore
dotnet run
```

Check console output for port:
```
Now listening on: http://localhost:5181
```

### Test
```bash
curl -i http://localhost:5181/ping
```

## Run on fixed port
```bash
dotnet run --urls "http://localhost:5000"
```

## Configuration

Edit `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "Redis": "localhost:6379"
  },
  "RateLimiting": {
    "RefillRate": 5.0,
    "Capacity": 10.0,
    "CostPerRequest": 1.0,
    "KeyTtl": "00:10:00",
    "MaxRetries": 6,
    "KeyPrefix": "rl:"
  }
}
```

## How It Works
- One Redis key per client + route
- Stores `tokens` and last timestamp
- Refill based on elapsed time
- Uses Redis optimistic concurrency to avoid race conditions
- Retries on conflict

## Verify Rate Limiting
```bash
for i in {1..30}; do
  curl -i http://localhost:5181/ping
done
```

## Inspect Redis
```bash
docker exec -it redis redis-cli
KEYS rl:*
HGETALL rl:127.0.0.1:/ping
```

## Cleanup
```bash
docker stop redis
docker rm redis
```
