# 🚦 Swagger Filtering for Development-Only Endpoints

When building ASP.NET Core apps, it's common to expose diagnostics or test endpoints during development. These should not appear in production API documentation.

The **`SwaggerDevelopmentOnlyExtensions`** provide helper methods for Swashbuckle so you can:

* Automatically **hide `[DevelopmentOnly]` endpoints** outside Development.
* Optionally **group endpoints by `ApiExplorer.GroupName`** into separate Swagger docs (e.g. `v1` for public APIs, `Test` for diagnostics).

This document explains how to hide `[DevelopmentOnly]` endpoints from Swagger (OpenAPI) documentation when the application is not running in the **Development** environment.

## Why Exclude Development-Only Endpoints?

Endpoints marked with `[DevelopmentOnly]` are meant for local testing, diagnostics, or simulation of error conditions. They should never be exposed in staging or production environments — not just for security reasons, but also to avoid cluttering the Swagger UI with irrelevant APIs.

By default, Swashbuckle will include **all controllers and actions** in the OpenAPI specification, regardless of environment. To fix this, we introduce a small **Swagger extension** that filters them out.

## 🔧 Extension Methods

### `ExcludeDevelopmentOnlyEndpointsOutsideDev`

```csharp
services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Main API", Version = "v1" });
    c.ExcludeDevelopmentOnlyEndpointsOutsideDev(env);
});
```

* Includes all endpoints when `env.IsDevelopment()`.
* Omits controllers/actions decorated with `[DevelopmentOnly]` otherwise.

### `ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup`

```csharp
services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Main API", Version = "v1" });
    c.SwaggerDoc("Test", new OpenApiInfo { Title = "Diagnostics", Version = "dev" });
    c.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(env, defaultGroup: "v1");
});
```

* Hides `[DevelopmentOnly]` endpoints outside Development.
* Routes endpoints into Swagger docs based on `ApiExplorer.GroupName`.
* Falls back to `defaultGroup` (usually `v1`) when no group is set.

This allows you to:

* Keep **production APIs** documented in `v1`.
* Show **diagnostics/test APIs** only in a separate `Test` doc, visible only in Development.

---

### Key Points

- In **Development**: All endpoints are included.
- In **Production / Staging**: Any controller or action with `[DevelopmentOnly]` is excluded.
- Use grouping if you want separate Swagger docs for diagnostics/test APIs; otherwise, stick with the simpler filter.

This ensures Swagger UI matches the intended surface area of your API for each environment.

## Usage

In `Program.cs` (or wherever you configure Swagger), you can choose between two extension methods depending on your needs:

### 1. Hide Development-only endpoints (simplest case)

If you just want to automatically exclude `[DevelopmentOnly]` endpoints in non-development environments:

```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.ExcludeDevelopmentOnlyEndpointsOutsideDev(builder.Environment);

    c.SwaggerDoc("v1", new OpenApiInfo { Title = "My API", Version = "v1" });
});
```

In **Development**, all endpoints (including test/diagnostic ones) will be included.
In **Production** or **Staging**, any action or controller marked with `[DevelopmentOnly]` will be excluded.

---

### 2. Hide Development-only endpoints **and** group by `ApiExplorer.GroupName`

If you also want to split endpoints into multiple Swagger documents (e.g. `v1` for production APIs and `Test` for diagnostic endpoints):

```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Main API",
        Version = "v1",
        Description = "Public production endpoints"
    });

    // Only visible in Development
    c.SwaggerDoc("Test", new OpenApiInfo
    {
        Title = "Diagnostics",
        Version = "dev",
        Description = "Development/test-only endpoints"
    });

    // Exclude `[DevelopmentOnly]` endpoints outside Dev
    // and route endpoints to the correct Swagger doc by ApiExplorer group
    c.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(builder.Environment, defaultGroup: "v1");
});
```

- Endpoints without a group (`ApiExplorer.GroupName`) go into `v1`.
- Endpoints with `[ApiExplorerSettings(GroupName = "Test")]` go into the `Test` document.
- `[DevelopmentOnly]` endpoints are **only included in Dev**.

---

👉 Use **`ExcludeDevelopmentOnlyEndpointsOutsideDev`** if you only need filtering.
👉 Use **`ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup`** if you also want to split endpoints into multiple Swagger documents.


That’s it! When running in production, `[DevelopmentOnly]` endpoints won’t appear in the OpenAPI document.

## 🧪 Testing Tips

* Run your app in **Development** and verify both `v1` and `Test` docs exist.
* Switch to **Production** and confirm:

    * `v1` remains available.
    * `Test` disappears.
    * Any `[DevelopmentOnly]` endpoints are excluded from all docs.

---

✅ This pattern keeps Swagger clean, prevents accidental exposure of test-only endpoints, and works seamlessly with the `[DevelopmentOnly]` attribute used elsewhere in your project.

## 📚 References

* [`DevelopmentOnlyAttribute`](./development-only-endpoints.md): ensures runtime access is restricted.
* `SwaggerDevelopmentOnlyExtensions`: filters and groups endpoints at the documentation level.
