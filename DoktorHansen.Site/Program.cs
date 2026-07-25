using DoktorHansen.Site.DependencyInjection;
using DoktorHansen.WebInfra;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args)
    .AddSiteServices();

var app = builder.Build();

// Traefik (the k3s ingress) terminates TLS and forwards plain HTTP to the pod
// on port 8080, so the app would otherwise see every request as `http`. Honour
// the X-Forwarded-Proto / X-Forwarded-For headers it sets so the app knows the
// real scheme and client IP (correct absolute URLs, secure auth cookies, and
// no HTTPS-redirect loop). This must run before any middleware that reads the
// scheme (e.g. UseHttpsRedirection). KnownIPNetworks/KnownProxies are cleared
// because the proxy is the in-cluster Traefik pod at an unpredictable address;
// only it can reach the pod, so trusting the forwarded headers is safe here.
var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedHeaders.KnownIPNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaders);

app.UseHttpsRedirection();
app.UseStaticFiles();

// Error handling is registered early so it wraps everything below it —
// routing, dev-only endpoints, and auth. This lets a DevelopmentOnly 404 (in
// Production) or an auth 401/403 render the same styled error views as any
// other request, so a dev-only endpoint is indistinguishable from one that
// does not exist. Re-execution runs back through UseRouting to reach
// ErrorController, so this must sit above UseRouting.
app.UseSiteErrorHandling();

app.UseRouting();

app.UseDevelopmentOnlyEndpoints();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/swagger/v1/swagger.json", "DoktorHansen.Site API v1");
        o.SwaggerEndpoint("/swagger/Test/swagger.json", "DoktorHansen.Site – Test");
        o.RoutePrefix = "swagger";
    });
}

app.MapControllers();
app.MapRazorPages();
app.MapDefaultControllerRoute();
app.MapHealthEndpoints();

app.Run();

public partial class Program { }
