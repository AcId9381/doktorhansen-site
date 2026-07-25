using System.Security.Claims;
using DoktorHansen.Site.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace DoktorHansen.Site.DependencyInjection;

/// <summary>
/// Authentication-related DI helpers.
/// </summary>
public static class AuthenticationExtensions
{
    /// <summary>
    /// Configures authentication for the application: a cookie session scheme
    /// (with API-friendly 401/403 handling for <c>/api/*</c> routes) plus, outside
    /// Development, an OpenID Connect challenge scheme (Google) that populates the
    /// cookie. Also wires the app-side role allowlist.
    /// </summary>
    /// <param name="services">The service collection to extend.</param>
    /// <param name="config">App configuration (binds the <c>Oidc</c> section).</param>
    /// <param name="environment">Current hosting environment.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    /// <remarks>
    /// <para>
    /// Sign-in/session scheme: <see cref="AuthSchemes.Cookie"/>. It remains the
    /// default authenticate, sign-in, and challenge scheme, so an unauthenticated
    /// <c>/api/*</c> request still gets a <c>401</c> (not an interactive redirect).
    /// Interactive logins route through the cookie's <c>LoginPath</c>:
    /// <c>/auth/login</c> (the dev stub) in Development, and <c>/auth/challenge</c>
    /// (which challenges OpenID Connect) elsewhere.
    /// </para>
    /// <para>
    /// The OpenID Connect handler (<see cref="AuthSchemes.Oidc"/>) is registered
    /// only outside Development — matching the card's "real OIDC runs in
    /// Production/Staging only". It signs the user into the cookie scheme and
    /// stores no tokens (sign-in only).
    /// </para>
    /// </remarks>
    public static IServiceCollection AddAppAuthentication(
        this IServiceCollection services,
        IConfiguration config,
        IWebHostEnvironment environment)
    {
        var isDevelopment = environment.IsDevelopment();

        // App-side allowlist -> roles. Google issues no app roles, so a signed-in
        // principal's subject/email is matched against config on every request.
        services.AddOptions<RoleAllowlistOptions>()
            .Bind(config.GetSection(RoleAllowlistOptions.SectionName));
        // Stateless (depends only on IOptionsMonitor), so a singleton is safe even
        // though IClaimsTransformation runs on every AuthenticateAsync. Revisit the
        // lifetime if this ever gains per-request state.
        services.AddSingleton<IClaimsTransformation, RoleAllowlistClaimsTransformation>();

        var authBuilder = services.AddAuthentication(AuthSchemes.Cookie)
            .AddCookie(AuthSchemes.Cookie, o =>
            {
                // In Development the stub signs the cookie directly; elsewhere the
                // login path kicks off the OpenID Connect challenge.
                o.LoginPath = isDevelopment ? "/auth/login" : "/auth/challenge";
                o.AccessDeniedPath = "/Error/403";
                o.Cookie.Name = ".DoktorHansen.Site";
                o.SlidingExpiration = true;
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;

                o.Events = new CookieAuthenticationEvents
                {
                    OnRedirectToLogin = ctx =>
                    {
                        if (ctx.Request.Path.StartsWithSegments("/api"))
                        {
                            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return Task.CompletedTask;
                        }
                        ctx.Response.Redirect(ctx.RedirectUri);
                        return Task.CompletedTask;
                    },
                    OnRedirectToAccessDenied = ctx =>
                    {
                        if (ctx.Request.Path.StartsWithSegments("/api"))
                        {
                            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                            return Task.CompletedTask;
                        }
                        ctx.Response.Redirect(ctx.RedirectUri);
                        return Task.CompletedTask;
                    }
                };
            });

        if (!isDevelopment)
        {
            AddGoogleOpenIdConnect(authBuilder, config);

            // Fail fast at boot on a missing setting (e.g. the k8s Secret holding
            // Oidc:ClientSecret was not mounted) rather than only surfacing it as a
            // runtime error on the first login challenge. ValidateOnStart runs after
            // configuration is fully assembled, so it sees every source.
            services.AddOptions<OpenIdConnectOptions>(AuthSchemes.Oidc)
                .Validate(o => !string.IsNullOrWhiteSpace(o.Authority),
                    "Oidc:Authority is required outside Development. See docs/authentication.md.")
                .Validate(o => !string.IsNullOrWhiteSpace(o.ClientId),
                    "Oidc:ClientId is required outside Development. See docs/authentication.md.")
                .Validate(o => !string.IsNullOrWhiteSpace(o.ClientSecret),
                    "Oidc:ClientSecret is required outside Development — provide it via user-secrets or the " +
                    "Oidc__ClientSecret env var (k8s Secret). See docs/authentication.md.")
                .ValidateOnStart();
        }

        return services;
    }

    /// <summary>
    /// Adds the Google OpenID Connect challenge scheme: Authorization Code + PKCE,
    /// <c>response_mode=query</c>, scopes <c>openid profile email</c>, sign-in only
    /// (<c>SaveTokens = false</c>). It signs the user into the cookie scheme.
    /// </summary>
    private static void AddGoogleOpenIdConnect(AuthenticationBuilder authBuilder, IConfiguration config)
    {
        authBuilder.AddOpenIdConnect(AuthSchemes.Oidc, o =>
        {
            o.Authority = config["Oidc:Authority"];
            o.ClientId = config["Oidc:ClientId"];
            o.ClientSecret = config["Oidc:ClientSecret"];

            // Confirm the cookie holds the session; OIDC only challenges.
            o.SignInScheme = AuthSchemes.Cookie;

            // Authorization Code + PKCE, confidential client, code returned on the
            // query string (a top-level GET redirect, so SameSite=Lax cookies work).
            o.ResponseType = "code";
            o.ResponseMode = "query";
            o.UsePkce = true;

            // Sign-in only: no downstream API calls, so keep no tokens.
            o.SaveTokens = false;
            o.GetClaimsFromUserInfoEndpoint = false;

            o.Scope.Clear();
            o.Scope.Add("openid");
            o.Scope.Add("profile");
            o.Scope.Add("email");

            o.CallbackPath = "/signin-oidc";
            o.SignedOutCallbackPath = "/signout-callback-oidc";

            // Google's "name" claim is the display name; surface it as the
            // principal's Name so User.Identity.Name is populated.
            o.TokenValidationParameters.NameClaimType = "name";

            // The app is always served over HTTPS in Production (Traefik terminates
            // TLS and ForwardedHeaders restores the scheme). Force the correlation
            // and nonce cookies Secure so the round-trip through Google is not
            // silently dropped, and keep them SameSite=Lax to survive the
            // cross-site GET redirect back to the callback.
            o.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
            o.CorrelationCookie.SameSite = SameSiteMode.Lax;
            o.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;
            o.NonceCookie.SameSite = SameSiteMode.Lax;
        });
    }
}
