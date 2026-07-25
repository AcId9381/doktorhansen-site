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

namespace DoktorHansen.WebInfra.Test
{
    public sealed class SwaggerDevelopmentOnlyExtensionsTests
    {
        private class DummyController
        {
            [DevelopmentOnly]
            public void DevOnlyAction() { }

            public void NormalAction() { }
        }

        private static ApiDescription BuildApiDescription(MethodInfo method, string? groupName = null)
        {
            var cad = new ControllerActionDescriptor
            {
                ControllerTypeInfo = method.DeclaringType!.GetTypeInfo(),
                MethodInfo = method,
                EndpointMetadata = method.GetCustomAttributes(true).Cast<object>().ToList()
            };

            return new ApiDescription
            {
                ActionDescriptor = cad,
                GroupName = groupName
            };
        }

        private static IWebHostEnvironment FakeEnv(string envName)
        {
            var env = Substitute.For<IWebHostEnvironment>();
            env.EnvironmentName = envName;
            return env;
        }

        private static Func<string, ApiDescription, bool> BuildPredicate(
            IWebHostEnvironment env,
            Action<SwaggerGenOptions> configure)
        {
            var services = new ServiceCollection();
            services.AddSingleton(env);
            services.AddLogging();

            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "Main", Version = "v1" });
                c.SwaggerDoc("Test", new OpenApiInfo { Title = "Diagnostics", Version = "dev" });

                configure(c);
            });

            using var provider = services.BuildServiceProvider();
            var genOptions = provider.GetRequiredService<IOptions<SwaggerGeneratorOptions>>().Value;

            genOptions.DocInclusionPredicate.Should().NotBeNull();
            return genOptions.DocInclusionPredicate!;
        }

        [Fact]
        public void OutsideDevelopment_DevOnly_Endpoints_Are_Excluded()
        {
            // Arrange
            var env = FakeEnv(Environments.Production);
            var predicate = BuildPredicate(env, c => c.ExcludeDevelopmentOnlyEndpointsOutsideDev(env));

            // Act
            var devOnlyMi = typeof(DummyController).GetMethod(nameof(DummyController.DevOnlyAction))!;
            var devOnlyApi = BuildApiDescription(devOnlyMi);

            // Assert
            predicate("v1", devOnlyApi).Should().BeFalse();
        }

        [Fact]
        public void OutsideDevelopment_Normal_Endpoints_Are_Included()
        {
            // Arrange
            var env = FakeEnv(Environments.Production);
            var predicate = BuildPredicate(env, c => c.ExcludeDevelopmentOnlyEndpointsOutsideDev(env));

            // Act
            var normalMi = typeof(DummyController).GetMethod(nameof(DummyController.NormalAction))!;
            var normalApi = BuildApiDescription(normalMi);

            // Assert
            predicate("v1", normalApi).Should().BeTrue();
        }

        [Fact]
        public void InDevelopment_All_Endpoints_Are_Included()
        {
            // Arrange
            var env = FakeEnv(Environments.Development);
            var predicate = BuildPredicate(env, c => c.ExcludeDevelopmentOnlyEndpointsOutsideDev(env));

            // Act
            var devOnlyMi = typeof(DummyController).GetMethod(nameof(DummyController.DevOnlyAction))!;
            var normalMi  = typeof(DummyController).GetMethod(nameof(DummyController.NormalAction))!;

            // Assert
            predicate("v1", BuildApiDescription(devOnlyMi)).Should().BeTrue();
            predicate("v1", BuildApiDescription(normalMi)).Should().BeTrue();
        }

        [Fact]
        public void Grouping_Falls_Back_To_DefaultGroup_When_GroupName_Is_Null()
        {
            // Arrange
            var env = FakeEnv(Environments.Development);
            var predicate = BuildPredicate(env, c => c.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(env, defaultGroup: "v1"));

            // Act
            var normalMi = typeof(DummyController).GetMethod(nameof(DummyController.NormalAction))!;
            var api = BuildApiDescription(normalMi, groupName: null);

            // Assert
            predicate("v1", api).Should().BeTrue("null GroupName maps to defaultGroup 'v1'");
            predicate("Test", api).Should().BeFalse("action without GroupName should not appear in 'Test'");
        }

        [Fact]
        public void Grouping_Uses_Explicit_GroupName_When_Present()
        {
            // Arrange
            var env = FakeEnv(Environments.Development);
            var predicate = BuildPredicate(env, c => c.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(env, defaultGroup: "v1"));

            // Act
            var normalMi = typeof(DummyController).GetMethod(nameof(DummyController.NormalAction))!;
            var api = BuildApiDescription(normalMi, groupName: "Test");

            // Assert
            predicate("Test", api).Should().BeTrue();
            predicate("v1", api).Should().BeFalse();
        }

        [Fact]
        public void OutsideDevelopment_Grouping_Still_Applies_And_DevOnly_Actions_Are_Excluded()
        {
            // Arrange
            var env = FakeEnv(Environments.Production);
            var predicate = BuildPredicate(env, c => c.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(env, defaultGroup: "v1"));

            // Act
            var devOnlyMi = typeof(DummyController).GetMethod(nameof(DummyController.DevOnlyAction))!;
            var normalMi  = typeof(DummyController).GetMethod(nameof(DummyController.NormalAction))!;

            var devOnlyApiV1  = BuildApiDescription(devOnlyMi, groupName: "v1");
            var normalApiTest = BuildApiDescription(normalMi,  groupName: "Test");
            var normalApiNull = BuildApiDescription(normalMi,  groupName: null);

            // Assert
            predicate("v1", devOnlyApiV1).Should().BeFalse();
            predicate("Test", normalApiTest).Should().BeTrue();
            predicate("v1", normalApiTest).Should().BeFalse();
            predicate("v1", normalApiNull).Should().BeTrue();
            predicate("Test", normalApiNull).Should().BeFalse();
        }

        [Fact]
        public void InDevelopment_Grouping_Applies_But_DevOnly_Is_Included()
        {
            // Arrange
            var env = FakeEnv(Environments.Development);
            var predicate = BuildPredicate(env, c => c.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(env, defaultGroup: "v1"));

            // Act
            var devOnlyMi = typeof(DummyController).GetMethod(nameof(DummyController.DevOnlyAction))!;
            var devOnlyApiTest = BuildApiDescription(devOnlyMi, groupName: "Test");

            // Assert
            predicate("Test", devOnlyApiTest).Should().BeTrue();
            predicate("v1", devOnlyApiTest).Should().BeFalse();
        }
    }
}
