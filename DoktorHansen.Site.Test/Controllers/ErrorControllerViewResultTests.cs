using DoktorHansen.Site.Controllers;
using DoktorHansen.Site.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace DoktorHansen.Site.Test.Controllers;

public sealed class ErrorControllerViewResultTests
{
    private static ErrorController CreateController(DefaultHttpContext http, bool isDevelopment)
    {
        var logger = NullLogger<ErrorController>.Instance;

        var env = Substitute.For<IWebHostEnvironment>();
        env.EnvironmentName.Returns(isDevelopment ? Environments.Development : Environments.Production);

        var accessor = Substitute.For<IHttpContextAccessor>();
        accessor.HttpContext.Returns(http);

        return new ErrorController(logger, env, accessor);
    }

    private static ErrorViewModel ExpectModel(ViewResult view)
    {
        view.Model.Should().NotBeNull().And.BeOfType<ErrorViewModel>();
        return (ErrorViewModel)view.Model!;
    }

    private static Exception CreateExceptionWithStack(string message = "boom")
    {
        try
        {
            throw new InvalidOperationException(message);
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    // --- /error (500 landing) --------------------------------------------------

    [Fact]
    public void Error_In_Development_Should_Return_Error_View_And_Model_With_Details()
    {
        // Arrange
        var http = new DefaultHttpContext();
        var feature = Substitute.For<IExceptionHandlerPathFeature>();
        feature.Error.Returns(CreateExceptionWithStack("boom"));
        feature.Path.Returns("/some/path");
        http.Features.Set(feature);

        var sut = CreateController(http, isDevelopment: true);

        // Act
        var result = sut.Error();

        // Assert
        var view = result.Should().BeOfType<ViewResult>().Subject;
        view.ViewName.Should().Be("Error");

        var model = ExpectModel(view);
        model.StatusCode.Should().Be(500);
        model.RequestPath.Should().Be("/some/path");
        model.QueryString.Should().BeNullOrEmpty();
        model.ExceptionMessage.Should().Be("boom");
        model.StackTrace.Should().NotBeNullOrEmpty();
        model.ShowDetails.Should().BeTrue();
        model.TraceId.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Error_In_Production_Should_Hide_Exception_Details()
    {
        // Arrange
        var http = new DefaultHttpContext();
        var feature = Substitute.For<IExceptionHandlerPathFeature>();
        feature.Error.Returns(CreateExceptionWithStack("boom"));
        feature.Path.Returns("/oops");
        http.Features.Set(feature);

        var sut = CreateController(http, isDevelopment: false);

        // Act
        var result = sut.Error();

        // Assert
        var view = result.Should().BeOfType<ViewResult>().Subject;
        view.ViewName.Should().Be("Error");

        var model = ExpectModel(view);
        model.StatusCode.Should().Be(500);
        model.RequestPath.Should().Be("/oops");
        model.QueryString.Should().BeNullOrEmpty();
        model.ExceptionMessage.Should().Be("boom");
        model.StackTrace.Should().NotBeNullOrEmpty();
        model.ShowDetails.Should().BeFalse();
    }

    // --- /error/{statusCode} mapping ------------------------------------------

    [Theory]
    [InlineData(401, "Forbidden")]
    [InlineData(403, "Forbidden")]
    [InlineData(404, "NotFound")]
    [InlineData(500, "Error")]
    [InlineData(418, "Error")]
    public void HttpStatusError_Should_Select_Correct_View_And_Model(int statusCode, string expectedView)
    {
        // Arrange
        var http = new DefaultHttpContext();

        var reexecute = Substitute.For<IStatusCodeReExecuteFeature>();
        reexecute.OriginalPath.Returns("/original/path");
        reexecute.OriginalQueryString.Returns("?q=1");
        http.Features.Set(reexecute);

        var sut = CreateController(http, isDevelopment: true);

        // Act
        var result = sut.HttpStatusError(statusCode);

        // Assert
        var view = result.Should().BeOfType<ViewResult>().Subject;
        view.ViewName.Should().Be(expectedView);

        var model = ExpectModel(view);
        model.StatusCode.Should().Be(statusCode);
        model.RequestPath.Should().Be("/original/path");
        model.QueryString.Should().Be("?q=1");
        model.ShowDetails.Should().BeTrue(); // dev
        model.TraceId.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void HttpStatusError_In_Production_Should_Set_ShowDetails_False()
    {
        // Arrange
        var http = new DefaultHttpContext();
        var reexecute = Substitute.For<IStatusCodeReExecuteFeature>();
        reexecute.OriginalPath.Returns("/p");
        reexecute.OriginalQueryString.Returns("?x=y");
        http.Features.Set(reexecute);

        var sut = CreateController(http, isDevelopment: false);

        // Act
        var result = sut.HttpStatusError(404);

        // Assert
        var view = result.Should().BeOfType<ViewResult>().Subject;
        view.ViewName.Should().Be("NotFound");

        var model = ExpectModel(view);
        model.StatusCode.Should().Be(404);
        model.RequestPath.Should().Be("/p");
        model.QueryString.Should().Be("?x=y");
        model.ShowDetails.Should().BeFalse();
    }
}
