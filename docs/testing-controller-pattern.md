# 🧪 Testing Controllers in DoktorHansen

This document describes the **testing pattern** we use for ASP.NET Core controllers in DoktorHansen.  
The goal is to have **both realistic integration tests** (end-to-end, with DI/auth/middleware) *and*  
**focused controller-level tests** that validate view models and branching logic.

---

## 1. Integration Testing with `TestingWebAppFactory`

For end-to-end behavior, we use [`WebApplicationFactory<T>`](https://learn.microsoft.com/aspnet/core/test/integration-tests).  
Our custom factory (`TestingWebAppFactory`) lets us:

- Run against **Development** or **Production** environments
- Inject a **fake auth handler** (`TestAuthHandler`) controlled per-request via headers
- Use `HttpClient` extensions (`AsAnonymous()`, `AsUser(...)`) to simulate login/roles
- Control `AllowAutoRedirect` to observe 302 redirects directly

### Example

```csharp
[Fact]
public async Task Dev_TestAuthorize_When_Anonymous_Should_Redirect_To_Login()
{
    var resp = await _client.AsAnonymous().GetAsync("/error/test/auth");

    resp.StatusCode.Should().Be(HttpStatusCode.Redirect);
    resp.Headers.Location!.ToString().Should().Contain("/auth/login");
}
```

---

## 2. Fake Authentication with `TestAuthHandler`

We override authentication with a custom handler.  
Per-request, the test client can specify headers:

- `X-Test-Auth: off` → anonymous
- `X-Test-User: Alice` → sets the user name
- `X-Test-Roles: RoleA,RoleB` → assigns roles

This allows testing **anonymous**, **authenticated**, and **role-based** access paths.

---

## 3. Unit-Style Controller Tests

For **finer control**, we instantiate controllers directly, with mocks for dependencies (`ILogger`, `IWebHostEnvironment`, `IHttpContextAccessor`).

Benefits:

- No full ASP.NET pipeline required
- Can simulate `IExceptionHandlerPathFeature` and `IStatusCodeReExecuteFeature`
- Can assert strongly typed `ViewResult.Model`

### Example

```csharp
[Fact]
public void Error_In_Development_Should_Return_Error_View_And_Model_With_Details()
{
    // Arrange
    var env = Substitute.For<IWebHostEnvironment>();
    env.EnvironmentName.Returns("Development");
    var logger = Substitute.For<ILogger<ErrorController>>();
    var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
    accessor.HttpContext.Features.Set<IExceptionHandlerPathFeature>(
        new ExceptionHandlerFeature { Error = new InvalidOperationException("boom") }
    );

    var sut = new ErrorController(logger, env, accessor);

    // Act
    var result = sut.Error() as ViewResult;

    // Assert
    result!.ViewName.Should().Be("Error");
    var model = result.Model.As<ErrorViewModel>();
    model.ExceptionMessage.Should().Be("boom");
    model.ShowDetails.Should().BeTrue();
}
```

---

## 4. Guidelines

- ✅ Use **integration tests** for "does the pipeline work?"  
- ✅ Use **controller tests** for "does branching and model building work?"  
- ✅ Always assert both the **view name** and **model fields**  
- ✅ For role-based endpoints, cover **with role** and **without role** cases  
- ✅ For dev-only endpoints, assert **404 in Production**  

---

## 5. Template for New Controller Tests

When writing new tests, use the following structure:

```csharp
public sealed class MyControllerTests
{
    private readonly HttpClient _client;

    public MyControllerTests(TestingWebAppFactory factory)
    {
        _client = factory.CreateClient(new() { AllowAutoRedirect = false });
    }

    [Fact]
    public async Task Example_Integration_Test()
    {
        // Arrange
        var client = _client.AsUser("Alice", "Admin");

        // Act
        var resp = await client.GetAsync("/mycontroller/action");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public void Example_Controller_Unit_Test()
    {
        // Arrange
        var env = Substitute.For<IWebHostEnvironment>();
        env.EnvironmentName.Returns("Development");
        var logger = Substitute.For<ILogger<MyController>>();
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };

        var sut = new MyController(logger, env, accessor);

        // Act
        var result = sut.SomeAction() as ViewResult;

        // Assert
        result!.ViewName.Should().Be("SomeView");
        var model = result.Model.As<MyViewModel>();
        model.Should().NotBeNull();
    }
}
```

---

## 6. Summary

This two-layer testing approach ensures:

- **Confidence**: full-stack tested via `TestingWebAppFactory`
- **Precision**: controller logic verified with mock-driven unit tests
- **Flexibility**: easy to simulate auth/env without modifying app code
