# Authentication & Authorization

How sign-in works in DoktorHansen.Site: a cookie session populated either by a
development stub or by **OpenID Connect (Google)**, with application roles
assigned from a config-driven allowlist.

> Read this before touching `AuthController`, `AuthenticationExtensions`, the
> `Authentication/` folder, the login/logout UI, or the OIDC secret plumbing in
> `deploy/`.

---

## The two schemes

| Scheme | Name | Role |
|--------|------|------|
| Cookie | `AppCookie` | **Sign-in / session.** Holds the authenticated principal regardless of how the user signed in. Default authenticate, sign-in, and challenge scheme. |
| OpenID Connect | `oidc` | **Interactive challenge** (Google). Registered **only outside Development**. Signs the user into the cookie; stores no tokens. |

Scheme names live in one place — [`AuthSchemes`](../DoktorHansen.Site/Authentication/AuthSchemes.cs) —
so the controller, DI wiring, and tests never drift on a magic string.

### Why the cookie stays the challenge scheme

The cookie remains the default **challenge** scheme even in Production. That
keeps the existing API contract: an unauthenticated `/api/*` request gets a
plain `401` (see `OnRedirectToLogin` in
[`AuthenticationExtensions`](../DoktorHansen.Site/DependencyInjection/AuthenticationExtensions.cs)),
never a `302` to Google. Interactive logins are routed to OIDC through the
cookie's `LoginPath` (`/auth/challenge`), and OIDC is challenged **explicitly**
by `AuthController` — never as the framework default.

---

## Login & logout flow

`LoginPath` differs by environment:

- **Development** → `/auth/login` — the `[DevelopmentOnly]` **stub** signs a
  principal straight into the cookie (no external provider). It returns `404`
  outside Development. An optional `role` query param picks the tier to sign in
  as (see [Dev-stub roles](#dev-stub-roles-sign-in-as-a-tier) below); the bare
  `/auth/login` defaults to **Admin** for back-compat.
- **Production / Staging** → `/auth/challenge` — issues an OIDC challenge; the
  handler redirects to Google and, on return to `/signin-oidc`, signs the user
  into the cookie. In Development this path falls back to the stub (OIDC is not
  wired), so it never reaches the network.

**Logout** (`POST /auth/logout`, antiforgery-protected) clears the cookie.
Google publishes **no** `end_session_endpoint`, so RP-initiated logout is not
possible — clearing the local cookie is the effective sign-out. The
`SignedOutCallbackPath` (`/signout-callback-oidc`) is configured for
completeness only.

The header UI ([`_Layout.cshtml`](../DoktorHansen.Site/Views/Shared/_Layout.cshtml))
shows the signed-in user with a **logout** button, or a **login** link
(pointing at the right path for the environment) when anonymous. In Development
it also renders a small **dev role switcher** (`admin` / `user` links) next to
login, so you can hop between tiers without editing URLs; it is not rendered
outside Development.

### Dev-stub roles (sign in as a tier)

To exercise the anonymous / non-admin / Admin tiers locally, the dev stub takes
an optional `role`:

| Request | Signed-in tier |
|---------|----------------|
| `/auth/login` | **Admin** (default — back-compat) |
| `/auth/login?role=Admin` | Admin |
| `/auth/login?role=User` | authenticated **non-admin** |
| *(logout / never signing in)* | anonymous |

- `role` is matched **case-insensitively** against the known roles (`Admin`,
  `User`) and canonicalised; an **unknown** role is a **`400`**, never a silent
  Admin sign-in.
- The stub sets the role claim **directly**, so a `User` session is genuinely
  non-admin — the allowlist transformation keys on `sub`/email, and the stub's
  synthetic `dev-<role>` subject matches no allowlist entry, so it can't
  accidentally inherit Admin.
- This is **Development-only** and has no effect on the real OIDC path: outside
  Development `/auth/login` is a `404` and roles come solely from the
  [allowlist](#roles-the-app-side-allowlist).

---

## Roles: the app-side allowlist

Google authenticates a user but issues **no application roles**. Roles are
assigned by [`RoleAllowlistClaimsTransformation`](../DoktorHansen.Site/Authentication/RoleAllowlistClaimsTransformation.cs),
which matches the signed-in principal's **subject (`sub`) or email** against the
allowlist in configuration and adds the corresponding role claims.

```jsonc
// appsettings.json — non-secret, committed
"Oidc": {
  "Roles": {
    "Admin": [ "you@example.com" ],
    "User":  []
  }
}
```

- Matching is **case-insensitive** and checks both subject and email.
- The **subject (`sub`) is immutable** and always trusted. An **email is only
  matched when the provider asserts `email_verified == true`** — an unverified
  or attacker-controlled email never inherits a role. Keying an entry on the
  subject is the most robust choice.
- Roles are recomputed on **every** request (not baked into the cookie), so an
  allowlist change takes effect on the next request without a re-login.
- The transformation is **idempotent** and only ever *adds* roles — it never
  strips claims set by the handler (including the test handler).

### Threat model note

The allowlist above keys `Admin` on a `gmail.com` email, which is safe today:
the consent screen is in **Testing** mode (only vetted test users authenticate)
and the email-verification gate blocks unverified matches. Before exposing the
app beyond Testing-mode users — a Production/verified consent screen, or adding a
Workspace domain — prefer keying sensitive roles on the immutable **`sub`** so a
role can never ride in on a re-registered or spoofed email address.

There is a **two-layer** allowlist: Google's consent screen is in *Testing*
mode, so only accounts on its **Test users** list can authenticate at all; the
app-side allowlist above then decides their role.

### Authorization policy

An `Admin` policy (`RequireRole("Admin")`) is registered in
[`ServiceCollectionExtensions`](../DoktorHansen.Site/DependencyInjection/ServiceCollectionExtensions.cs).
Protect routes with `[Authorize(Policy = "Admin")]` (or `[Authorize]` for any
authenticated user).

---

## Google client & secrets

The Google OAuth client is already registered:

- **ClientId** (non-secret, lives in `appsettings.json`):
  `YOUR_CLIENT_ID.apps.googleusercontent.com`
- **Authority**: `https://accounts.google.com`
- **Flow**: Authorization Code + PKCE, confidential client, `response_type=code`,
  `response_mode=query`, scopes `openid profile email`, `SaveTokens = false`.
- **Redirect URIs registered** with Google:
  - `https://doktorhansen.dev/signin-oidc` (prod)
  - `https://localhost:7126/signin-oidc` (local test)

The **client secret** (`GOCSPX-…`) is never committed. It is supplied via the
`Oidc:ClientSecret` configuration key from environment-specific stores.

### Local (dev) — user-secrets

The project carries a fixed `UserSecretsId`. Set the secret once:

```bash
dotnet user-secrets --project DoktorHansen.Site set "Oidc:ClientSecret" "GOCSPX-..."
```

Note that this only takes effect in **Development** — and Development uses the
`[DevelopmentOnly]` stub, which needs no secret. So user-secrets are stored for
completeness but are **not** how you exercise the real Google flow locally; for
that, see below.

### Running the real Google flow locally

The OIDC handler is registered only **outside** Development, so testing the real
Google round-trip means running in a non-Development environment. There's a
catch: user-secrets load **only in Development**, so in `Staging`/`Production`
the `Oidc:ClientSecret` from user-secrets is ignored and startup fails its
validation (`Oidc:ClientSecret is required outside Development`). Supply the
secret the same way Production does instead — the **`Oidc__ClientSecret` env
var** (`__` maps to `Oidc:ClientSecret`), which loads in every environment.

Run over **HTTPS** on the registered callback port — the correlation/nonce
cookies are `Secure`, so plain HTTP silently drops them and the sign-in fails
(PowerShell; the env vars live only for that terminal session):

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Staging"
$env:Oidc__ClientSecret = "GOCSPX-..."
dotnet run --project DoktorHansen.Site --no-launch-profile --urls "https://localhost:7126"
```

`--no-launch-profile` is needed because the launch profiles pin
`ASPNETCORE_ENVIRONMENT=Development`. Prerequisites (all one-time):

- Trust the local dev cert: `dotnet dev-certs https --trust`.
- The `https://localhost:7126/signin-oidc` redirect URI is already registered
  with the Google client (see above); the `--urls` port must match it.
- Your Google account must be on the client's **Test users** list (the consent
  screen is in Testing mode).

Then browse to `https://localhost:7126` and use the header **login** link →
Google → back to home signed in, and **logout** to clear the cookie. Note that
no `Admin`-gated route is exposed outside Development (`/api/test/admin-only` is
`[DevelopmentOnly]` → `404`), so a local run verifies sign-in but not the
allowlist role mapping — that mapping is covered by the unit tests.

### Production — k8s Secret

The prod overlay injects the secret as the `Oidc__ClientSecret` env var (the
`__` maps to the `Oidc:ClientSecret` key), which overrides the appsettings
layer. Create the Secret out-of-band, once, in the prod namespace:

```bash
kubectl -n doktorhansen-prod create secret generic oidc-google \
  --from-literal=client-secret='GOCSPX-...'
```

The reference is wired in
[`deploy/k8s/overlays/prod/deployment-patch.yaml`](../deploy/k8s/overlays/prod/deployment-patch.yaml).
The Secret is **not** part of Kustomize and never lands in git.

---

## Proxy & cookie correctness (Traefik)

Traefik terminates TLS and forwards plain HTTP to the pod. `Program.cs` already
honours `X-Forwarded-Proto`/`X-Forwarded-For` (see the `ForwardedHeaders` block),
so the app sees the real `https` scheme — required for the callback URL and
secure cookies to be correct.

The OIDC handler's **correlation** and **nonce** cookies are set
`SecurePolicy = Always` and `SameSite = Lax`. Because the flow uses
`response_mode=query`, the return from Google is a top-level **GET** redirect,
which `Lax` cookies survive; `Always` ensures they are only sent over the HTTPS
the proxy guarantees.

---

## Environment matrix

| | Development | Staging / Production |
|-|-------------|----------------------|
| OIDC handler registered | ❌ | ✅ |
| Login | `/auth/login` stub (`[DevelopmentOnly]`) | `/auth/challenge` → Google |
| Client secret source | not needed (stub login) | `Oidc__ClientSecret` env var — k8s Secret `oidc-google` in prod, or set manually for local OIDC testing |
| `/api/*` unauthenticated | `401` | `401` |

---

## Tests

- `Authentication/RoleAllowlistClaimsTransformationTests` — allowlist → role
  mapping (subject, email, case-insensitivity, no-match, idempotency, anonymous).
- `Controllers/AuthControllerTests` — dev stub sign-in & return-url safety, dev
  challenge fallback, stub `404` in Production, and that the effective challenge
  scheme stays the cookie in Production.
- `Controllers/TestApiControllerTests` — authorized-vs-anonymous access,
  including the `Admin` policy via `/api/test/admin-only`, and dev-only endpoints
  returning `404` in Production.

The integration tests keep the `TestAuthHandler` bypass (`X-Test-*` headers);
they never contact Google.
