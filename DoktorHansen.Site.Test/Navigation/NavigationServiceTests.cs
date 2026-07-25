using System.Security.Claims;

using DoktorHansen.Site.Authentication;
using DoktorHansen.Site.Navigation;

using FluentAssertions;

using Xunit;

namespace DoktorHansen.Site.Test.Navigation;

public sealed class NavigationServiceTests
{
    private static NavigationService CreateSut() => new(new PageRegistry());

    private static ClaimsPrincipal Anonymous() => new(new ClaimsIdentity());

    private static ClaimsPrincipal Authenticated(params string[] roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, "TestUser") };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        // A non-null authentication type makes Identity.IsAuthenticated true.
        var identity = new ClaimsIdentity(claims, "TestAuth", ClaimTypes.Name, ClaimTypes.Role);
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public void GetVisiblePages_When_Anonymous_Should_Return_Only_Public_Pages()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var pages = sut.GetVisiblePages(Anonymous());

        // Assert
        pages.Should().OnlyContain(page => page.Access == AccessLevel.Public);
        pages.Select(page => page.Title).Should().Equal("Home", "About");
    }

    [Fact]
    public void GetVisiblePages_When_Authenticated_NonAdmin_Should_Add_Authenticated_But_Not_Admin()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var pages = sut.GetVisiblePages(Authenticated());

        // Assert
        pages.Select(page => page.Title).Should().Equal("Home", "About", "My Profile");
        pages.Should().NotContain(page => page.Access == AccessLevel.Admin);
    }

    [Fact]
    public void GetVisiblePages_When_Admin_Should_Return_All_Pages()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var pages = sut.GetVisiblePages(Authenticated(AppRoles.Admin));

        // Assert
        pages.Select(page => page.Title).Should().Equal("Home", "About", "My Profile", "Admin");
    }

    [Fact]
    public void GetVisiblePages_Should_Be_Ordered_By_Order()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var pages = sut.GetVisiblePages(Authenticated(AppRoles.Admin));

        // Assert
        pages.Select(page => page.Order).Should().BeInAscendingOrder();
    }
}
