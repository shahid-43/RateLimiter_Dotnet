using Microsoft.AspNetCore.Mvc;

namespace RedisTokenBucketRateLimiter.Controllers;

[ApiController]
[Route("api/test")]
public class TestController : ControllerBase
{
    [HttpGet("fast")]
    public IActionResult Fast()
    {
        return Ok("OK");
    }
}