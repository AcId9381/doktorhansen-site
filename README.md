# DoktorHansen.Site

A personal website and portfolio project — the code behind **[doktorhansen.net](https://doktorhansen.net)**.

Built end to end to keep my backend / full-stack and DevOps skills sharp: a **.NET 10 / C# 14** ASP.NET Core app with real authentication, role-based access, a full test suite, and a self-hosted CI/CD deployment.

> **Note:** this is a curated public snapshot of a private repository. The application, libraries, tests, CI, and documentation are here; the deployment manifests and infrastructure specifics (Kubernetes overlays, hostnames, secrets plumbing) are kept private.

## Highlights

- **Authentication & authorization** — Google **OpenID Connect** sign-in over a cookie session, an app-side **role allowlist**, and an `Admin` policy. A `[DevelopmentOnly]` stub login (with a selectable role) keeps local development fast without hitting Google.
- **Role-aware navigation** — a central page registry is the single source of truth; a view component renders only the links the current visitor can reach (public / authenticated / admin), mirroring the controllers' `[Authorize]` attributes.
- **Access-tiered pages** — public, authenticated, and admin-only pages exercising each tier end to end.
- **Robust error handling** — RFC 7807 ProblemDetails for APIs and styled error views for browsers, plus `[DevelopmentOnly]` endpoints that return 404 outside Development.
- **Theming** — multiple theme families with light/dark variants, CSS-variable driven, with no flash-of-unstyled-content.
- **Health checks & OpenAPI** — readiness/liveness endpoints, and Swagger docs that hide dev-only endpoints outside Development.

## Tech

**.NET 10 / C# 14** · ASP.NET Core MVC + Razor · **Tailwind CSS** · xUnit · NSubstitute · FluentAssertions · Docker · GitHub Actions

## Architecture

- `DoktorHansen.Site/` — the web application (controllers, views, view components, DI wiring).
- `Libraries/` — shared libraries, including `DoktorHansen.WebInfra` (reusable web infrastructure such as the `[DevelopmentOnly]` attribute and ProblemDetails helpers).
- `DoktorHansen.Site.Test/` and `Libraries/*.Test/` — the test suite.
- `docs/` — engineering docs: coding guidelines, the controller testing pattern, API-doc style, authentication, navigation, and Swagger setup.

## Testing

A two-layer strategy: fast **controller unit tests** (mocked dependencies, asserting view models and branching) plus **integration tests** via `WebApplicationFactory` with a fake auth handler to drive anonymous / authenticated / role-based paths end to end — around **200 tests** in total.

## CI/CD & hosting

- **CI** — GitHub Actions builds and runs the full suite on every push (`.github/workflows/ci.yml`).
- **Containerized** — a multi-stage `Dockerfile` produces the runtime image.
- **Self-hosted** — the live site runs in a self-managed **k3s** cluster on a cloud VPS, behind Traefik with automatic TLS (cert-manager + Let's Encrypt), with a Raspberry Pi cluster for development; releases are promoted from dev to prod by moving container-image tags. *(The exact manifests live in the private repo.)*

## Running locally

```bash
dotnet build DoktorHansen.sln
dotnet test  DoktorHansen.sln
dotnet run --project DoktorHansen.Site
```

In Development, sign in via the stub at `/auth/login` (add `?role=User` for a non-admin session). Outside Development, sign-in uses Google OIDC.

---

Live at **[doktorhansen.net](https://doktorhansen.net)** · more about me on **[LinkedIn](https://www.linkedin.com/in/mhansen90/)**
