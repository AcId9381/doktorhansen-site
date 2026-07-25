# Reusing Swagger Setup Across Web Apps

This app uses a shared helper from **DoktorHansen.WebInfra** to:
- Hide `[DevelopmentOnly]` endpoints outside Development
- Keep multiple Swagger docs (e.g., `v1` and `Test`) tidy
- Pull XML docs automatically

## 1) Reference the shared library

### Option A — Project reference (same solution)
```xml
<!-- YourWebApp/YourWebApp.csproj -->
<ItemGroup>
  <ProjectReference Include="..\Libraries\DoktorHansen.WebInfra\DoktorHansen.WebInfra.csproj" />
</ItemGroup>
```

### Option B — NuGet package
If you pack and publish `DoktorHansen.WebInfra`:
```xml
<ItemGroup>
  <PackageReference Include="DoktorHansen.WebInfra" Version="x.y.z" />
</ItemGroup>
```

## 2) Enable XML docs in the web app

```xml
<!-- YourWebApp/YourWebApp.csproj -->
<PropertyGroup>
  <GenerateDocumentationFile>true</GenerateDocumentationFile>
  <NoWarn>$(NoWarn);1591</NoWarn> <!-- optional: ignore missing XML on privates -->
</PropertyGroup>
```

## 3) Use the shared extension in DI

Add a small DI helper in your web app (or reuse an existing one).

```csharp
// YourWebApp/DependencyInjection/SwaggerExtensions.cs
using System.Reflection;
using DoktorHansen.WebInfra; // ⬅️ from shared lib
using Microsoft.OpenApi.Models;

namespace YourWebApp.DependencyInjection;

public static class SwaggerExtensions
{
    public static IServiceCollection AddSwaggerWithXmlDocs(
        this IServiceCollection services,
        IWebHostEnvironment environment)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            // Public doc
            c.SwaggerDoc("v1", new OpenApiInfo { Title = "YourWebApp API", Version = "v1" });

            // Optional dev-only doc
            if (environment.IsDevelopment())
            {
                c.SwaggerDoc("Test", new OpenApiInfo
                {
                    Title = "YourWebApp – Test",
                    Version = "dev",
                    Description = "Diagnostics & dev-only endpoints"
                });
            }

            // XML docs from this assembly + any others copied to output
            var thisXml = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var thisXmlPath = Path.Combine(AppContext.BaseDirectory, thisXml);
            if (File.Exists(thisXmlPath))
                c.IncludeXmlComments(thisXmlPath, includeControllerXmlComments: true);

            foreach (var xml in Directory.EnumerateFiles(AppContext.BaseDirectory, "*.xml"))
                if (!string.Equals(xml, thisXmlPath, StringComparison.OrdinalIgnoreCase))
                    c.IncludeXmlComments(xml, includeControllerXmlComments: true);

            c.SupportNonNullableReferenceTypes();
            c.DescribeAllParametersInCamelCase();

            // 🔑 Shared logic: hide [DevelopmentOnly] outside Dev + group by ApiExplorer GroupName
            c.ExcludeDevOnlyAndGroupByApiExplorerGroup(environment, defaultGroup: "v1");
        });

        return services;
    }
}
```

## 4) Wire it up in `Program.cs`

```csharp
var builder = WebApplication.CreateBuilder(args);

// …other services
builder.Services.AddSwaggerWithXmlDocs(builder.Environment);

var app = builder.Build();

// …your pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/swagger/v1/swagger.json", "YourWebApp v1");
        o.SwaggerEndpoint("/swagger/Test/swagger.json", "YourWebApp – Test"); // only exists in Dev
        o.RoutePrefix = "swagger";
    });
}

app.MapControllers();
app.Run();
```

## 5) Group endpoints into docs (optional)

Use `ApiExplorerSettings` to send dev-only endpoints to the **Test** doc:

```csharp
[ApiController]
[Route("api/test")]
[ApiExplorerSettings(GroupName = "Test")]
[DevelopmentOnly] // from WebInfra
public sealed class TestApiController : ControllerBase
{
    [HttpGet("ping")] public IActionResult Ping() => Ok("pong");
}
```

Endpoints without a group go to the default doc (**v1**) via the `defaultGroup` parameter you set in `ExcludeDevOnlyAndGroupByApiExplorerGroup`.

## Common pitfalls

- **Multiple DocInclusionPredicate calls**: Only set it once. The shared extension handles both filtering and grouping.
- **XML docs missing**: Ensure `<GenerateDocumentationFile>true</GenerateDocumentationFile>` is set and the XML lands in your output folder.
- **Dev-only still visible in prod**: Confirm `DOTNET_ENVIRONMENT` or `ASPNETCORE_ENVIRONMENT` is **not** `Development` in your deployed environment.

That’s it—drop this recipe into any app referencing **DoktorHansen.WebInfra** and you’ll get consistent, safe Swagger docs everywhere.
