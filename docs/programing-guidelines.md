# Programming Style & Guidelines

> **Scope:** These guidelines apply to all code in this repository (web app, libraries, tests).
> They follow modern .NET best practices **plus** a few project-specific rules called out with ✅.

---

## 1) Language & Project Baseline

- Target **.NET 10** (C# 14 features allowed where they help readability).
- Enable nullable reference types: `<Nullable>enable</Nullable>`.
- Treat warnings seriously; avoid suppressing without a comment/rationale.
- Prefer **async/await** end-to-end; avoid blocking calls (`.Result`, `.Wait()`).

The target framework and C# language version are set once in
`Directory.Build.props` and inherited by every project — bump them there, not per
`.csproj`:

```xml
<!-- Directory.Build.props -->
<PropertyGroup>
  <TargetFramework>net10.0</TargetFramework>
  <LangVersion>14.0</LangVersion>
</PropertyGroup>
```

Individual projects then only declare what's specific to them:

```xml
<!-- csproj baseline -->
<PropertyGroup>
  <Nullable>enable</Nullable>
  <ImplicitUsings>enable</ImplicitUsings>
</PropertyGroup>
```

---

## 2) Class & API Design

### ✅ Prefer primary constructors
Use **primary constructors** when they express intent clearly and reduce boilerplate.

```csharp
public sealed class PromptInfoProvider(ILogger<PromptInfoProvider> logger) : IPromptInfoProvider
{
    public string GetPrompt() => $"[{DateTimeOffset.UtcNow:HH:mm:ss} UTC] • DoktorHansen";
}
```

Use regular constructors if you need:
- Overloads,
- Complex validation logic,
- Or you need `base(...)` constructor chaining.

### ✅ Small, single-responsibility classes
- Keep classes focused; extract collaborators behind interfaces when a class does “more than one thing”.
- Prefer composition over inheritance.

### ✅ Use interfaces / abstraction (DI- & test-friendly)
- Define narrow interfaces in the **domain where they’re consumed**.
- Inject abstractions, not concretes, except at composition root (`Program.cs` / DI).

```csharp
public interface IClock { DateTimeOffset UtcNow { get; } }
public sealed class SystemClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; }

// Usage
public sealed class TokenService(IClock clock) { /* ... */ }
```

---

## 3) Formatting & Readability

### ✅ Braces **always required** for `if/else/for/foreach/while`
Even for single statements.

```csharp
// Good
if (isEnabled)
{
    DoThing();
}
else
{
    DoOtherThing();
}
```

### Line length & spacing
- Keep lines readable (~120 chars soft limit).
- One top-level type per file.
- File-scoped namespaces preferred.

### Naming
- **PascalCase**: types, methods, public properties, constants.
- **camelCase**: parameters, locals, private fields (prefix `_` for private fields only if it improves clarity).
- Avoid abbreviations unless industry-standard.

---

## 4) Exceptions, Logging & Errors

- Throw exceptions for **exceptional** conditions, not control flow.
- When catching, **log & rethrow** or **translate** to domain-specific exceptions.
- Use structured logging: `logger.LogInformation("User {UserId} logged in", userId);`

### Web APIs
- Return `ProblemDetails` for errors (Hellang middleware configured).
- Prefer explicit `ProducesResponseType` attributes.
- Include XML doc summaries; keep Swagger descriptions concise.

---

## 5) ASP.NET Core: Controllers, Endpoints & Filters

- Mark API controllers with `[ApiController]`; use attribute routing.
- Keep actions **thin**: orchestration only; push logic to services.
- Validate inputs via model validation and guard clauses.

```csharp
[ApiController]
[Route("api/widgets")]
public sealed class WidgetsController(IWidgetService svc) : ControllerBase
{
    /// <summary>Get a widget by id.</summary>
    [HttpGet("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(WidgetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id)
    {
        var dto = await svc.GetAsync(id);
        return dto is null ? NotFound() : Ok(dto);
    }
}
```

- Development-only endpoints must use `[DevelopmentOnly]` attribute.  
- Group “test” endpoints under Swagger group `Test`.

---

## 6) Razor Views & TagHelpers

### ✅ Prefer utility/service classes over complex code in `.cshtml`
- Keep views **simple** (formatting, basic conditions, loops).
- Move data shaping, complex conditions, and formatting helpers to **services** or **TagHelpers**.

```csharp
// Utility (example)
public static class MoneyFormatter
{
    public static string Format(decimal amount, string currency) =>
        string.Format(CultureInfo.InvariantCulture, "{0:N2} {1}", amount, currency);
}
```

Usage in `.cshtml`:
```csharp
@MoneyFormatter.Format(Model.Total, "DKK")
```

---

## 7) Dependency Injection

- Register all app services in `ServiceCollectionExtensions` (or feature-specific modules).
- Lifetime guidance:
  - `Singleton` for stateless, deterministic services.
  - `Scoped` for per-request dependencies (EF DbContext, request-bound state).
  - `Transient` for lightweight, stateless services.

- Configure authentication/authorization centrally; ensure APIs return **401/403** (no HTML redirects) for `/api/*`.

---

## 8) Async & I/O

- Prefer `async` all the way; avoid `Task.Run` on ASP.NET threads.
- Cancellation: accept `CancellationToken` in public async APIs where it makes sense.
- Use `await using` for IAsyncDisposable resources.

---

## 9) Collections & LINQ

- Favor clarity over clever queries.
- Avoid multiple enumerations of `IEnumerable<T>` unless buffered.
- Consider `ToList()`/`ToArray()` at boundaries to control materialization.

---

## 10) Configuration & Options

- Bind options using `IOptions<T>` / `IOptionsMonitor<T>`.
- Validate options on startup with `.ValidateDataAnnotations()` or custom validators.
- Don’t read `IConfiguration` directly deep in the code; map to options once.

---

## 11) File, Path & Environment

- Prefer `IWebHostEnvironment`/`IHostEnvironment` for environment checks (`env.IsDevelopment()`).
- Use `Path.Combine` (never hardcode separators).
- For user-supplied file names, validate & normalize.

---

## 12) XML Documentation & Swagger

- Public controllers, actions, and public services should have concise XML docs.
- Use `<summary>` and brief `<remarks>` where useful.
- Keep response docs consistent with attributes (status codes, content types).

---

## 13) Testing

### ✅ Test frameworks & libraries
- **xUnit** for tests.
- **FluentAssertions** for clear, intention-revealing assertions.
- **NSubstitute** for mocking/stubbing. (**Do not use Moq** in this repo.)

```csharp
public sealed class TokenServiceTests
{
    [Fact]
    public async Task CreateToken_Returns_ValidToken()
    {
        var clock = Substitute.For<IClock>();
        clock.UtcNow.Returns(DateTimeOffset.Parse("2025-01-01T00:00:00Z"));

        var sut = new TokenService(clock);

        var token = await sut.CreateAsync("user-123");

        token.Should().NotBeNullOrWhiteSpace();
        token.Should().StartWith("user-123:");
    }
}
```

**General testing guidance**
- Follow **AAA** (Arrange-Act-Assert).
- Tests must be **deterministic**; isolate time, randomness, and I/O behind interfaces.
- One assertion **concept** per test (multiple FluentAssertions in the same concept is OK).
- Name tests as behavior statements, e.g. `MethodName_Should_DoWhat_When_Scenario`.

---

## 14) Source Layout

```
/DoktorHansen.Site              # Web project (presentation host)
/Libraries/DoktorHansen.Common  # Shared libraries
/docs                           # Documentation (synced into solution)
/tools                          # Repo tools & scripts
```

- Keep project references acyclic where possible.
- No business logic in `Program.cs`; use extension methods to keep it clean.

---

## 15) Analyzers & Formatting

- Use **dotnet-format** or IDE formatting; add an `.editorconfig` to pin conventions.
- Consider enabling Roslyn analyzers / style analyzers (e.g., IDExxxx) appropriate for the team.
- Avoid suppressions; if needed, justify with a comment.

Example `.editorconfig` snippet:
```ini
[*.cs]
indent_size = 4
csharp_new_line_before_open_brace = all
csharp_style_var_when_type_is_apparent = true:suggestion
csharp_style_expression_bodied_methods = when_possible:suggestion
dotnet_diagnostic.IDE0058.severity = suggestion
```

---

## 16) Performance & Allocations

- Measure before optimizing; prefer readability first.
- Avoid unnecessary allocations in hot paths; use `Span<T>`/**`ReadOnlySpan<T>`** when warranted.
- Cache expensive computations behind interfaces (and consider lifetimes).

---

## 17) Security

- Validate and encode all user input for views/HTML.
- Don’t log secrets. Use **Secret Manager** or environment variables for secrets.
- Set cookie flags: `HttpOnly`, `Secure`, `SameSite` (already configured).

---

## 18) Git & PR Hygiene

- Small, focused PRs with clear titles.
- Keep commit messages imperative and meaningful.
- Run tests and `Sync Docs (SolutionItems)` if you added/removed docs before opening a PR.

---

## 19) Samples (Do & Don’t)

**Primary constructors + DI (Do):**
```csharp
public sealed class EmailSender(ILogger<EmailSender> log, IEmailClient client) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(to)) throw new ArgumentException("Recipient required", nameof(to));
        return client.SendAsync(to, subject, body, ct);
    }
}
```

**If/else braces (Do):**
```csharp
if (user is null)
{
    return NotFound();
}
else
{
    return Ok(user);
}
```

**Move logic out of `.cshtml` (Do):**
```csharp
@* View *@
@MyDateFormatter.Humanize(Model.CreatedUtc, User)
```

---

## 20) When in Doubt

- Prefer clarity over cleverness.
- Favor explicitness in public APIs.
- If a choice improves **testability** or **maintainability**, it’s probably the right choice here.
- Keep these guidelines living—open a PR to refine when the team agrees.
