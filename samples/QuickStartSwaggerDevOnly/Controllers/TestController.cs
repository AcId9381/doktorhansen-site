using DoktorHansen.WebInfra;
using Microsoft.AspNetCore.Mvc;

namespace QuickStart.Controllers;

/// <summary>
/// Example controller with both public and dev-only endpoints.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TestController : ControllerBase
{
    /// <summary>Public endpoint, always visible in Swagger (v1).</summary>
    [HttpGet("ping")]
    [ApiExplorerSettings(GroupName = "v1")]
    public IActionResult Ping() => Ok("pong");

    /// <summary>Development-only diagnostics endpoint (hidden in non-Dev).</summary>
    [HttpGet("diagnostics")]
    [DevelopmentOnly]
    [ApiExplorerSettings(GroupName = "Test")]
    public IActionResult Diagnostics() => Ok(new { Info = "Only visible in Development" });
}
