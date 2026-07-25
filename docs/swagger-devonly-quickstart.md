# Swagger Development-Only Filter (Quick Start)

Hide `[DevelopmentOnly]` endpoints from Swagger/OpenAPI outside the Development environment.

---

## Setup

1. Install `DoktorHansen.WebInfra` (where the attribute & extensions live).
2. Annotate dev/test controllers or actions:

```csharp
[DevelopmentOnly]
[ApiController]
[Route("api/test")]
public class TestController : ControllerBase
{
    [HttpGet("ping")]
    public IActionResult Ping() => Ok("pong");
}
```

---

## Option A — Simple Filter

Use this if you only have one Swagger doc (e.g. `"v1"`):

```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "My API", Version = "v1" });
    c.ExcludeDevelopmentOnlyEndpointsOutsideDev(builder.Environment);
});
```

👉 In Production, `[DevelopmentOnly]` endpoints are **removed** from Swagger.

---

## Option B — Grouped Filter

Use this if you split your APIs into multiple docs (e.g. `"v1"` + `"Test"`):

```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Main API", Version = "v1" });
    c.SwaggerDoc("Test", new OpenApiInfo { Title = "Diagnostics", Version = "dev" });

    // Send endpoints into correct doc by ApiExplorer.GroupName
    c.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(
        builder.Environment,
        defaultGroup: "v1"
    );
});
```

👉 In Dev: both `"v1"` and `"Test"` docs are visible.  
👉 In Prod: `[DevelopmentOnly]` endpoints are **omitted entirely**.

---

## Key Points

- `[DevelopmentOnly]` = 404 in Production + hidden from Swagger docs.
- **Simple filter** = easiest if you only ship one doc.  
- **Grouped filter** = best if you publish a separate diagnostics doc.  
