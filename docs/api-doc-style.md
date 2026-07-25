# API Documentation Style Guide

This guide defines how we document ASP.NET Core controllers and actions using **XML documentation** that’s friendly to both **IntelliSense** and **Swagger**.

## Goals
- Clear IntelliSense tooltips for developers.
- Clean, human-readable Swagger descriptions.
- Consistent style across controllers/actions.
- Explicit “dev-only” behavior documented.

---

## Project Setup (once per project)

**Enable XML docs in `.csproj`:**
```xml
<PropertyGroup>
  <GenerateDocumentationFile>true</GenerateDocumentationFile>
  <NoWarn>$(NoWarn);1591</NoWarn>
</PropertyGroup>
```

**Swagger registration:**
- Include XML comments.
- Add `v1` doc + optional `Test` doc in Dev.
- Hide `[DevelopmentOnly]` endpoints outside Dev with a `DocInclusionPredicate`.

---

## Controller Documentation Pattern

**Controller-level XML doc should include:**
- `<summary>`: One-line purpose.
- `<remarks>`: 
  - Explain scope (e.g., dev-only).
  - Add a **“Possible responses”** bullet list with `StatusCodes` references.

**Example:**
```csharp
/// <summary>
/// Provides development-only endpoints for simulating common HTTP responses.
/// </summary>
/// <remarks>
/// <para>
/// Decorated with <see cref="DevelopmentOnlyAttribute"/>; outside Development, actions return
/// <c>404 Not Found</c> and are hidden.
/// </para>
/// <para><b>Possible responses across all endpoints:</b></para>
/// <list type="bullet">
///   <item><description><see cref="StatusCodes.Status200OK"/> — Success</description></item>
///   <item><description><see cref="StatusCodes.Status401Unauthorized"/> — Unauthorized</description></item>
///   <item><description><see cref="StatusCodes.Status403Forbidden"/> — Forbidden</description></item>
///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Hidden outside Development</description></item>
///   <item><description><see cref="StatusCodes.Status500InternalServerError"/> — Error</description></item>
/// </list>
/// </remarks>
```

**Grouping/Hiding:**
- Use `[ApiExplorerSettings(GroupName = "Test")]` to group dev/test endpoints.
- Use `[ApiExplorerSettings(IgnoreApi = true)]` to hide MVC-only (view) controllers from Swagger.

---

## Action Documentation Pattern (Hybrid Style)

Each action should include:

1. `<summary>`: One-liner.  
2. `<remarks>`: 
   - Short purpose/context.
   - **Responses bullet list** using `StatusCodes` for clickable IntelliSense:
     ```xml
     <para><b>Responses:</b></para>
     <list type="bullet">
       <item><description><see cref="StatusCodes.Status200OK"/> — Meaning</description></item>
       ...
     </list>
     ```
3. `<returns>`: Describe object/view.  
4. `<response code="XYZ">`: Human-friendly Swagger text like `200 OK — …`.  
   (This is what Swagger shows; the bullet list is for IDEs.)  
5. Attributes:
   - `[Produces("application/json")]` or `"application/problem+json"`.
   - `[ProducesResponseType(...)]` for each status code returned.

**Template:**
```csharp
/// <summary>Short one-line description.</summary>
/// <remarks>
/// Brief context, edge cases, or environment notes.
///
/// <para><b>Responses:</b></para>
/// <list type="bullet">
///   <item><description><see cref="StatusCodes.Status200OK"/> — Meaning</description></item>
///   <item><description><see cref="StatusCodes.Status400BadRequest"/> — Meaning</description></item>
///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Meaning</description></item>
/// </list>
/// </remarks>
/// <returns>Describe the return payload or view.</returns>
/// <response code="200">200 OK — Human-friendly description.</response>
/// <response code="400">400 Bad Request — Human-friendly description.</response>
/// <response code="404">404 Not Found — Human-friendly description.</response>
[HttpGet("route")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public IActionResult ActionName() { ... }
```

> **Tip:** The `[ProducesResponseType]` attributes are authoritative for the status codes Swagger documents; the XML `<response>` tags supply the **descriptions**.

---

## Dev-Only Endpoints

- Mark dev-only endpoints with `[DevelopmentOnly]`.
- Document dev-only behavior in action `<remarks>` and include **404 outside Dev** in the bullet list + `<response>`:
  ```xml
  <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development</description></item>
  ...
  /// <response code="404">404 Not Found — Outside Development.</response>
  ```
- Swagger filtering excludes `[DevelopmentOnly]` endpoints outside Dev (already implemented).

---

## Naming & Tone

- Use concise **active voice**: “Returns…”, “Requires…”, “Throws…”.  
- Use **consistent phrasing** in responses:
  - `200 OK — …`
  - `401 Unauthorized — …`
  - `403 Forbidden — …`
  - `404 Not Found — …`
  - `500 Internal Server Error — …`

---

## When to Document

- **Document thoroughly** when:
  - An action is stable/used externally.
  - Behavior differs by environment (Dev/Prod).
  - The action has multiple responses or non-obvious side effects.

- **Keep minimal** for early, hollow controllers; add full docs as behavior solidifies.

---

## Examples

### Auth check (API)
```csharp
/// <summary>Returns 200 OK if authenticated.</summary>
/// <remarks>
/// Sanity-checks auth; outside Development returns 404.
///
/// <para><b>Responses:</b></para>
/// <list type="bullet">
///   <item><description><see cref="StatusCodes.Status200OK"/> — Authenticated</description></item>
///   <item><description><see cref="StatusCodes.Status401Unauthorized"/> — Not authenticated</description></item>
///   <item><description><see cref="StatusCodes.Status404NotFound"/> — Outside Development</description></item>
/// </list>
/// </remarks>
/// <returns>JSON with <c>ok=true</c> and user name.</returns>
/// <response code="200">200 OK — Authenticated.</response>
/// <response code="401">401 Unauthorized — Not authenticated.</response>
/// <response code="404">404 Not Found — Outside Development.</response>
[HttpGet("auth-only")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public IActionResult AuthOnly() => Ok(new { ok = true, user = User.Identity?.Name });
```

### MVC Error Page
```csharp
/// <summary>Handles unhandled exceptions (500) and renders Error view.</summary>
/// <remarks>
/// Logs via <see cref="IExceptionHandlerPathFeature"/> and returns an Error view.
///
/// <para><b>Responses:</b></para>
/// <list type="bullet">
///   <item><description><see cref="StatusCodes.Status200OK"/> — Error view rendered</description></item>
///   <item><description><see cref="StatusCodes.Status500InternalServerError"/> — Underlying cause</description></item>
/// </list>
/// </remarks>
/// <returns>Error view with <see cref="ErrorViewModel"/>.</returns>
/// <response code="200">200 OK — Error view rendered.</response>
/// <response code="500">500 Internal Server Error — Underlying exception.</response>
[Route("error")]
public IActionResult Error() => View(...);
```

---

## Do & Don’t

**Do**
- Use the **hybrid pattern** (bullet list + `<response>`).
- Reference `StatusCodes` in bullet lists for clickable IntelliSense.
- Keep controller summaries short; move details to `<remarks>`.
- Use `[ProducesResponseType]` for every returned status.

**Don’t**
- Duplicate long payload schemas in XML docs (let Swagger infer from action signatures/models).
- Over-document hollow/temporary endpoints — focus on stable surfaces.

---

## PR Checklist

- [ ] Controller summary + remarks added.
- [ ] Each action has: summary, remarks with bullet responses, returns, `<response>` tags.
- [ ] `[Produces(...)]` and `[ProducesResponseType(...)]` reflect real behavior.
- [ ] Dev-only actions include 404 outside Dev in docs.
- [ ] Builds with XML docs enabled (no spurious warnings).
