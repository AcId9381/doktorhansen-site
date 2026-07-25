using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DoktorHansen.WebInfra;

/// <summary>
/// Registration helpers for wiring a standardized <see cref="ProblemDetailsFactory"/>
/// into ASP.NET Core applications.
/// </summary>
/// <remarks>
/// <para>
/// This module provides an extension method for replacing the default
/// <see cref="ProblemDetailsFactory"/> with <see cref="StandardProblemDetailsFactory"/>,
/// which enriches all <see cref="ProblemDetails"/> / <see cref="ValidationProblemDetails"/>
/// responses with uniform diagnostic metadata (e.g., <c>traceId</c>, <c>timestamp</c>, <c>path</c>, <c>query</c>).
/// </para>
///
/// <para>
/// The registration is additive and uses <see>
///     <cref>ServiceCollectionDescriptorExtensions.TryAdd{TService}(IServiceCollection, ServiceDescriptor)</cref>
/// </see>
/// to ensure a <see cref="TimeProvider"/> is available (defaults to <see cref="TimeProvider.System"/>).
/// If your app registers a custom <see cref="TimeProvider"/> (e.g., for testing), it will not be overridden.
/// </para>
///
/// <para><b>Ordering &amp; compatibility:</b></para>
/// <list type="bullet">
///   <item><description>
///   Call this during service configuration (typically alongside <c>AddControllers()</c>).
///   </description></item>
///   <item><description>
///   Works with ASP.NET Core’s built-in <see cref="DefaultProblemDetailsFactory"/> (the factory used internally is
///   resolved and decorated by <see cref="StandardProblemDetailsFactory"/>).
///   </description></item>
///   <item><description>
///   Compatible with <c>Hellang.Middleware.ProblemDetails</c>; when both are used, your middleware can still shape
///   status codes and exception mapping while the factory ensures consistent metadata.
///   </description></item>
/// </list>
/// </remarks>
/// <example>
/// Typical registration in your composition root:
/// <code><![CDATA[
/// builder.Services
///     .AddControllers();
///
/// builder.Services
///     .AddStandardProblemDetailsFactory(); // replaces the default ProblemDetailsFactory
/// ]]></code>
///
/// If you need a custom time source (e.g., deterministic tests):
/// <code><![CDATA[
/// builder.Services.AddSingleton<TimeProvider>(new MyFakeTimeProvider(clockStart));
/// builder.Services.AddStandardProblemDetailsFactory();
/// ]]></code>
/// </example>
public static class ProblemDetailsRegistrationExtensions
{
    /// <summary>
    /// Registers <see cref="StandardProblemDetailsFactory"/> as the application’s
    /// <see cref="ProblemDetailsFactory"/> and ensures a <see cref="TimeProvider"/>
    /// is available for timestamp enrichment.
    /// </summary>
    /// <param name="services">The DI service collection.</param>
    /// <returns>
    /// The same <see cref="IServiceCollection"/> instance for chaining.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This method:
    /// </para>
    /// <list type="bullet">
    ///   <item><description>
    ///   Ensures a <see cref="TimeProvider"/> is registered via <see>
    ///       <cref>ServiceCollectionDescriptorExtensions.TryAdd{TService}(IServiceCollection, ServiceDescriptor)</cref>
    ///   </see>
    ///   ; if none exists, uses <see cref="TimeProvider.System"/>.
    ///   </description></item>
    ///   <item><description>
    ///   Replaces <see cref="ProblemDetailsFactory"/> with <see cref="StandardProblemDetailsFactory"/> using <see cref="ServiceCollectionServiceExtensions.AddSingleton{TService}(IServiceCollection, Func{IServiceProvider,TService})"/>.
    ///   </description></item>
    /// </list>
    ///
    /// <para>
    /// The factory relies on framework options <see cref="ApiBehaviorOptions"/> and <see cref="ProblemDetailsOptions"/>,
    /// which are resolved from the container. If you customize these options (e.g., suppressing model state invalid filter),
    /// those behaviors will be honored and the results still enriched with the standard metadata.
    /// </para>
    /// </remarks>
    public static IServiceCollection AddStandardProblemDetailsFactory(this IServiceCollection services)
    {
        // Provide a TimeProvider if the app hasn't already registered one.
        services.TryAddSingleton(TimeProvider.System);

        // Replace the default ProblemDetailsFactory with our enriched implementation.
        services.AddSingleton<ProblemDetailsFactory>(sp =>
        {
            var apiBehavior = sp.GetRequiredService<IOptions<ApiBehaviorOptions>>();
            var problemOpts = sp.GetRequiredService<IOptions<ProblemDetailsOptions>>();
            var time        = sp.GetRequiredService<TimeProvider>();
            return new StandardProblemDetailsFactory(apiBehavior, problemOpts, time);
        });

        return services;
    }
}
