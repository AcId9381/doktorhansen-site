using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using NSubstitute;
using Swashbuckle.AspNetCore.SwaggerGen;
using Xunit;

namespace DoktorHansen.WebInfra.Test;

public sealed class SwaggerDevelopmentOnlyExtensionsControllerLevelTests
{
    [DevelopmentOnly]
    private sealed class DevOnlyController
    {
        public void ActionWithoutAttribute() { }
    }

    private static ApiDescription BuildApiDescription(MethodInfo methodInfo, string? group = null)
    {
        var controllerActionDescriptor = new ControllerActionDescriptor
        {
            ControllerTypeInfo = methodInfo.DeclaringType!.GetTypeInfo(),
            MethodInfo = methodInfo,
            ActionName = methodInfo.Name,
        };

        return new ApiDescription
        {
            ActionDescriptor = controllerActionDescriptor,
            GroupName = group
        };
    }

    private static Func<string, ApiDescription, bool> BuildPredicate(
        IWebHostEnvironment environment,
        Action<SwaggerGenOptions> configure)
    {
        var services = new ServiceCollection();
        services.AddSingleton(environment);
        services.AddSwaggerGen(options =>
        {
            configure(options);
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "t", Version = "v1" });
        });

        var sp = services.BuildServiceProvider();
        var generatorOptions = sp.GetRequiredService<IOptions<SwaggerGeneratorOptions>>().Value;
        generatorOptions.Should().NotBeNull("Swagger generator options must be created");

        return generatorOptions.DocInclusionPredicate;
    }

    [Fact]
    public void Production_ControllerHasDevOnly_Excludes_Action()
    {
        // Arrange
        var environment = Substitute.For<IWebHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Production);

        var predicate = BuildPredicate(environment,
            options => options.ExcludeDevelopmentOnlyEndpointsOutsideDev(Substitute.For<IWebHostEnvironment>()));

        var methodInfo = typeof(DevOnlyController).GetMethod(nameof(DevOnlyController.ActionWithoutAttribute))!;
        var apiDescription = BuildApiDescription(methodInfo, group: "v1");

        // Act
        var included = predicate("v1", apiDescription);

        // Assert
        included.Should().BeFalse("controller-level [DevelopmentOnly] must hide actions outside Development");
    }

    [Fact]
    public void Development_ControllerHasDevOnly_Includes_Action()
    {
        // Arrange
        var environment = Substitute.For<IWebHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Development);

        var predicate = BuildPredicate(
            environment,
            opts => opts.ExcludeDevelopmentOnlyEndpointsOutsideDev(environment)
        );

        var methodInfo = typeof(DevOnlyController).GetMethod(nameof(DevOnlyController.ActionWithoutAttribute))!;
        var apiDescription = BuildApiDescription(methodInfo, group: "v1");

        // Act
        var included = predicate("v1", apiDescription);

        // Assert
        included.Should().BeTrue("dev-only endpoints should be visible in Development");
    }

    [Fact]
    public void Production_ControllerHasDevOnly_GroupingExtension_StillExcludes_AndHonorsGroup()
    {
        // Arrange
        var environment = Substitute.For<IWebHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Production);

        var predicate = BuildPredicate(environment,
            options => options.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(
                Substitute.For<IWebHostEnvironment>(), defaultGroup: "v1"));

        var methodInfo = typeof(DevOnlyController).GetMethod(nameof(DevOnlyController.ActionWithoutAttribute))!;

        var apiV1Description   = BuildApiDescription(methodInfo, group: "v1");
        var apiTestDescription = BuildApiDescription(methodInfo, group: "Test");

        // Act
        var includedV1   = predicate("v1",   apiV1Description);
        var includedTest = predicate("Test", apiTestDescription);

        // Assert
        includedV1.Should().BeFalse();
        includedTest.Should().BeFalse();
    }
}
