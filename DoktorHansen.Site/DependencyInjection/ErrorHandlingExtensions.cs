using Hellang.Middleware.ProblemDetails;
using Microsoft.AspNetCore.Mvc;

using ProblemDetailsFactory = Microsoft.AspNetCore.Mvc.Infrastructure.ProblemDetailsFactory;

namespace DoktorHansen.Site.DependencyInjection;

public static class ErrorHandlingExtensions
{
    public static WebApplication UseSiteErrorHandling(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        // -------------------------
        // API branch: always RFC7807 problem+json
        // -------------------------
        app.UseWhen(IsApiRequest, api =>
        {
            api.UseProblemDetails();

            api.Use(async (ctx, next) =>
            {
                await next();

                if (!ctx.Response.HasStarted && ctx.Response.StatusCode == StatusCodes.Status404NotFound)
                {
                    var factory = ctx.RequestServices.GetRequiredService<ProblemDetailsFactory>();
                    var problem = factory.CreateProblemDetails(
                        ctx,
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: "The requested API endpoint was not found.");

                    await WriteProblemJson(ctx, problem);
                }
            });
        });

        // ------------------------------------------
        // Web (non-API) branch: render the error views by re-executing into the
        // ErrorController.
        //
        // Uses the framework's built-in re-execution rather than a hand-rolled
        // one. UseStatusCodePagesWithReExecute preserves the original status
        // code, and both middlewares populate IExceptionHandlerPathFeature /
        // IStatusCodeReExecuteFeature — which ErrorController reads to build the
        // view model. Content negotiation (HTML vs problem+json) is handled in
        // the controller.
        //
        // NOTE ON ORDER (see Program.cs): this runs *before* UseRouting and
        // UseDevelopmentOnlyEndpoints, so a DevelopmentOnly 404 (in Production)
        // and auth 401/403 are caught here and rendered the same way as any
        // unmapped route — a DevelopmentOnly endpoint is therefore
        // indistinguishable from one that does not exist.
        // ------------------------------------------
        app.UseWhen(ctx => !IsApiRequest(ctx), web =>
        {
            web.UseExceptionHandler("/error");
            web.UseStatusCodePagesWithReExecute("/error/{0}");
        });

        return app;
    }

    private static bool IsApiRequest(HttpContext ctx) =>
        ctx.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);

    private static async Task WriteProblemJson(HttpContext ctx, ProblemDetails problem)
    {
        ctx.Response.Clear();
        ctx.Response.StatusCode  = problem.Status ?? StatusCodes.Status500InternalServerError;
        ctx.Response.ContentType = "application/problem+json";
        await ctx.Response.WriteAsJsonAsync(problem);
    }
}
