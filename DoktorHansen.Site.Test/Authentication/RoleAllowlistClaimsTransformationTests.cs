using System.Security.Claims;
using DoktorHansen.Site.Authentication;
using FluentAssertions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace DoktorHansen.Site.Test.Authentication;

public sealed class RoleAllowlistClaimsTransformationTests
{
    private static RoleAllowlistClaimsTransformation CreateSut(RoleAllowlistOptions options)
    {
        var monitor = Substitute.For<IOptionsMonitor<RoleAllowlistOptions>>();
        monitor.CurrentValue.Returns(options);
        return new RoleAllowlistClaimsTransformation(monitor);
    }

    private static ClaimsPrincipal Authenticated(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "Test"));

    private static Claim[] VerifiedEmail(string email) =>
        [new Claim(ClaimTypes.Email, email), new Claim("email_verified", "true")];

    private static RoleAllowlistOptions Allowlist(string role, params string[] principals) =>
        new() { Roles = { [role] = principals } };

    [Fact]
    public async Task Should_Add_Role_When_Verified_Email_Is_Allowlisted()
    {
        // Arrange
        var sut = CreateSut(Allowlist("Admin", "boss@example.com"));
        var principal = Authenticated(VerifiedEmail("boss@example.com"));

        // Act
        var result = await sut.TransformAsync(principal);

        // Assert
        result.IsInRole("Admin").Should().BeTrue();
    }

    [Fact]
    public async Task Should_Add_Role_When_Subject_Is_Allowlisted()
    {
        // Arrange
        var sut = CreateSut(Allowlist("User", "google-subject-123"));
        var principal = Authenticated(new Claim(ClaimTypes.NameIdentifier, "google-subject-123"));

        // Act
        var result = await sut.TransformAsync(principal);

        // Assert
        result.IsInRole("User").Should().BeTrue();
    }

    [Fact]
    public async Task Should_Match_Allowlist_Case_Insensitively()
    {
        // Arrange
        var sut = CreateSut(Allowlist("Admin", "Boss@Example.com"));
        var principal = Authenticated(
            new Claim("email", "boss@example.com"),
            new Claim("email_verified", "true"));

        // Act
        var result = await sut.TransformAsync(principal);

        // Assert
        result.IsInRole("Admin").Should().BeTrue();
    }

    [Fact]
    public async Task Should_Not_Match_Email_When_Not_Verified()
    {
        // Arrange — an unverified (or attacker-controlled) email must not inherit
        // a role even if it matches an allowlist entry.
        var sut = CreateSut(Allowlist("Admin", "boss@example.com"));
        var principal = Authenticated(
            new Claim(ClaimTypes.Email, "boss@example.com"),
            new Claim("email_verified", "false"));

        // Act
        var result = await sut.TransformAsync(principal);

        // Assert
        result.IsInRole("Admin").Should().BeFalse();
    }

    [Fact]
    public async Task Should_Not_Match_Email_When_Verified_Claim_Absent()
    {
        // Arrange — no email_verified claim at all: treat as unverified.
        var sut = CreateSut(Allowlist("Admin", "boss@example.com"));
        var principal = Authenticated(new Claim(ClaimTypes.Email, "boss@example.com"));

        // Act
        var result = await sut.TransformAsync(principal);

        // Assert
        result.IsInRole("Admin").Should().BeFalse();
    }

    [Fact]
    public async Task Should_Not_Add_Role_When_Not_Allowlisted()
    {
        // Arrange
        var sut = CreateSut(Allowlist("Admin", "boss@example.com"));
        var principal = Authenticated(VerifiedEmail("nobody@example.com"));

        // Act
        var result = await sut.TransformAsync(principal);

        // Assert
        result.IsInRole("Admin").Should().BeFalse();
    }

    [Fact]
    public async Task Should_Grant_Only_The_Allowlisted_Role_Not_Others()
    {
        // Arrange — allowlisted for User only; must not leak into Admin.
        var options = new RoleAllowlistOptions
        {
            Roles =
            {
                ["Admin"] = ["boss@example.com"],
                ["User"] = ["member@example.com"]
            }
        };
        var sut = CreateSut(options);
        var principal = Authenticated(VerifiedEmail("member@example.com"));

        // Act
        var result = await sut.TransformAsync(principal);

        // Assert
        result.IsInRole("User").Should().BeTrue();
        result.IsInRole("Admin").Should().BeFalse();
    }

    [Fact]
    public async Task Should_Grant_Every_Role_A_Principal_Is_Allowlisted_For()
    {
        // Arrange — same principal listed under two roles gets both.
        var options = new RoleAllowlistOptions
        {
            Roles =
            {
                ["Admin"] = ["boss@example.com"],
                ["User"] = ["boss@example.com"]
            }
        };
        var sut = CreateSut(options);
        var principal = Authenticated(VerifiedEmail("boss@example.com"));

        // Act
        var result = await sut.TransformAsync(principal);

        // Assert
        result.IsInRole("Admin").Should().BeTrue();
        result.IsInRole("User").Should().BeTrue();
    }

    [Fact]
    public async Task Should_Not_Duplicate_Roles_When_Run_Twice()
    {
        // Arrange (IClaimsTransformation may run more than once per request)
        var sut = CreateSut(Allowlist("Admin", "boss@example.com"));
        var principal = Authenticated(VerifiedEmail("boss@example.com"));

        // Act
        await sut.TransformAsync(principal);
        var result = await sut.TransformAsync(principal);

        // Assert
        result.Claims.Count(c => c is { Type: ClaimTypes.Role, Value: "Admin" }).Should().Be(1);
    }

    [Fact]
    public async Task Should_Leave_Anonymous_Principal_Unchanged()
    {
        // Arrange
        var sut = CreateSut(Allowlist("Admin", "boss@example.com"));
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var result = await sut.TransformAsync(anonymous);

        // Assert
        result.Identity!.IsAuthenticated.Should().BeFalse();
        result.Claims.Should().BeEmpty();
    }
}
