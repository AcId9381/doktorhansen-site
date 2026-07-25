# Development-Only Endpoints in DoktorHansen.Site

This document describes how to implement, secure, and test endpoints that must only be accessible in the **Development** environment. Examples include error-simulation routes, diagnostic APIs, or test utilities.

---

## `[DevelopmentOnly]` Attribute

The `[DevelopmentOnly]` attribute is a custom filter that short-circuits requests outside Development.

```csharp
[ApiController]
[Route("api/test")]
[DevelopmentOnly]
public class TestApiController : ControllerBase
{
    [HttpGet("ping")]
    public IActionResult Ping() => Ok("pong");
}
```

### Behavior
- In **Development**: endpoint behaves normally.
- In **Production**, **Staging**, or others: endpoint returns **404 Not Found** (`NotFoundResult`).  
  This prevents leaking the existence of debug-only endpoints.

---

## Middleware Enforcement

The filter relies on a supporting middleware to guarantee consistency across the app:

```csharp
app.UseDevelopmentOnly();
```

### DevelopmentOnlyMiddlewareExtensions

```csharp
/// <summary>
/// Extension methods for registering development-only middleware.
/// Ensures requests to `[DevelopmentOnly]` endpoints are blocked outside Development.
/// </summary>
public static class DevelopmentOnlyMiddlewareExtensions
{
    /// <summary>
    /// Adds middleware that enforces <see cref="DevelopmentOnlyAttribute"/> globally.
    /// </summary>
    /// <param name="app">The <see cref="IApplicationBuilder"/> pipeline.</param>
    /// <returns>The same <see cref="IApplicationBuilder"/> instance for chaining.</returns>
    /// <remarks>
    /// - In Development, endpoints execute as normal.  
    /// - Outside Development, `[DevelopmentOnly]` endpoints always short-circuit to 404.  
    /// This prevents accidental exposure of test endpoints.
    /// </remarks>
    public static IApplicationBuilder UseDevelopmentOnly(this IApplicationBuilder app)
    {
        return app.UseMiddleware<DevelopmentOnlyMiddleware>();
    }
}
```

---

## Security Considerations

- Never expose `[DevelopmentOnly]` endpoints in Production.  
- Even authenticated users should not access them outside Development.  
- 404 response avoids leaking implementation details (vs. 403 Forbidden).

---

## Testing Notes

To verify behavior across environments:

### Integration Tests (with `WebApplicationFactory`)

```csharp
[Fact]
public async Task Prod_DevOnly_Endpoints_Should_Return_404()
{
    var prodClient = factory.CreateClientForEnvironment("Production", allowAutoRedirect: false);

    var r1 = await prodClient.GetAsync("/error/test/auth");
    var r2 = await prodClient.GetAsync("/error/test/401");
    var r3 = await prodClient.GetAsync("/error/test/403");
    var r4 = await prodClient.GetAsync("/error/test/500");

    r1.StatusCode.Should().Be(HttpStatusCode.NotFound);
    r2.StatusCode.Should().Be(HttpStatusCode.NotFound);
    r3.StatusCode.Should().Be(HttpStatusCode.NotFound);
    r4.StatusCode.Should().Be(HttpStatusCode.NotFound);
}
```

### Unit Tests (filter in isolation)

```csharp
[Fact]
public async Task NonDev_Environment_Should_Return_404()
{
    var env = Substitute.For<IWebHostEnvironment>();
    env.EnvironmentName.Returns("Production");

    var filter = new DevelopmentOnlyAttribute.DevelopmentOnlyAuthorizationFilter(env);
    var ctx = new AuthorizationFilterContext(
        new ActionContext { HttpContext = new DefaultHttpContext() },
        new List<IFilterMetadata>()
    );

    await filter.OnAuthorizationAsync(ctx);

    ctx.Result.Should().BeOfType<NotFoundResult>();
}
```

---

✅ By combining `[DevelopmentOnly]` and the middleware, we ensure dev-only endpoints are safe by default and automatically tested.
