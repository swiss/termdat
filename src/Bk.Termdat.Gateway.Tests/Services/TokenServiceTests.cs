#nullable enable
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Bk.Termdat.Gateway.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using NSubstitute;
using NUnit.Framework;
using OpenIdConnectOptions = Bk.Termdat.Gateway.Configuration.OpenIdConnectOptions;

namespace Bk.Termdat.Gateway.Tests.Services;

[TestFixture]
internal sealed class TokenServiceTests
{
    private IHttpClientFactory httpClientFactory = null!;
    private IHttpContextAccessor httpContextAccessor = null!;
    private FixedTimeProvider timeProvider = null!;
    private TokenService tokenService = null!;

    [SetUp]
    public void SetUp()
    {
        httpClientFactory = Substitute.For<IHttpClientFactory>();
        httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        timeProvider = new FixedTimeProvider(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));

        var oidcOptions = Options.Create(new OpenIdConnectOptions
        {
            Authority = "https://idp.example.test",
            ClientId = "client",
            ClientSecret = "secret",
            CallbackPath = "/auth/signin-oidc",
            SignedOutCallbackPath = "/auth/signout-callback-oidc",
            ResponseType = "code",
            SaveTokens = true,
            RequireHttpsMetadata = true,
            TokenEndpointPath = "/protocol/openid-connect/token",
            Scope = "oidc"
        });

        tokenService = new TokenService(
            httpClientFactory,
            httpContextAccessor,
            oidcOptions,
            timeProvider,
            NullLogger<TokenService>.Instance);
    }

    [Test]
    public async Task GetValidAccessToken_UserNotAuthenticated_ReturnsNullWithoutCallingTokenEndpoint()
    {
        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity()) };
        httpContextAccessor.HttpContext.Returns(httpContext);

        var result = await tokenService.GetValidAccessToken();

        Assert.That(result, Is.Null);
        httpClientFactory.DidNotReceive().CreateClient(Arg.Any<string>());
    }

    [Test]
    public async Task GetValidAccessToken_NoHttpContext_ReturnsNull()
    {
        httpContextAccessor.HttpContext.Returns(default(HttpContext));

        var result = await tokenService.GetValidAccessToken();

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetValidAccessToken_ValidUnexpiredToken_ReturnsCachedTokenWithoutRefresh()
    {
        var validJwt = CreateJwt(timeProvider.GetUtcNow().UtcDateTime.AddMinutes(5));
        using var scope = CreateAuthenticatedContext(validJwt, "refresh-token", out var authService);
        httpContextAccessor.HttpContext.Returns(scope.HttpContext);

        var result = await tokenService.GetValidAccessToken();

        Assert.That(result, Is.EqualTo(validJwt));
        httpClientFactory.DidNotReceive().CreateClient(Arg.Any<string>());
        await authService.DidNotReceive().SignInAsync(
            Arg.Any<HttpContext>(),
            Arg.Any<string?>(),
            Arg.Any<ClaimsPrincipal>(),
            Arg.Any<AuthenticationProperties?>());
    }

    [Test]
    public async Task GetValidAccessToken_TokenExpiringWithinSkew_RefreshesAndUpdatesCookieTokens()
    {
        var expiringJwt = CreateJwt(timeProvider.GetUtcNow().UtcDateTime.AddSeconds(15));
        var refreshedJwt = CreateJwt(timeProvider.GetUtcNow().UtcDateTime.AddMinutes(10));
        using var scope = CreateAuthenticatedContext(expiringJwt, "old-refresh-token", out var authService);
        httpContextAccessor.HttpContext.Returns(scope.HttpContext);

        Uri? capturedUri = null;
        string? capturedBody = null;
        using var handler = new StubHttpMessageHandler(async request =>
        {
            capturedUri = request.RequestUri;
            capturedBody = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    $$"""{"access_token":"{{refreshedJwt}}","refresh_token":"new-refresh-token","expires_in":600}""",
                    Encoding.UTF8,
                    "application/json")
            };
        });
        using var httpClient = new HttpClient(handler);
        httpClientFactory.CreateClient(TokenService.TokenHttpClientName).Returns(httpClient);

        AuthenticationProperties? signedInProps = null;
        authService.SignInAsync(
                Arg.Any<HttpContext>(),
                CookieAuthenticationDefaults.AuthenticationScheme,
                Arg.Any<ClaimsPrincipal>(),
                Arg.Do<AuthenticationProperties?>(p => signedInProps = p))
            .Returns(Task.CompletedTask);

        var result = await tokenService.GetValidAccessToken();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(refreshedJwt));
            Assert.That(capturedUri, Is.EqualTo(new Uri("https://idp.example.test/protocol/openid-connect/token")));
            Assert.That(capturedBody, Does.Contain("grant_type=refresh_token"));
            Assert.That(capturedBody, Does.Contain("refresh_token=old-refresh-token"));
            Assert.That(capturedBody, Does.Contain("client_id=client"));
            Assert.That(capturedBody, Does.Contain("client_secret=secret"));
            Assert.That(signedInProps?.GetTokenValue(OpenIdConnectParameterNames.AccessToken), Is.EqualTo(refreshedJwt));
            Assert.That(signedInProps?.GetTokenValue(OpenIdConnectParameterNames.RefreshToken), Is.EqualTo("new-refresh-token"));
        }
    }

    [Test]
    public async Task GetValidAccessToken_ExpiredTokenWithoutRefreshToken_ReturnsNullWithoutHttpCall()
    {
        var expiredJwt = CreateJwt(timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-5));
        using var scope = CreateAuthenticatedContext(expiredJwt, refreshToken: null, out _);
        httpContextAccessor.HttpContext.Returns(scope.HttpContext);

        var result = await tokenService.GetValidAccessToken();

        Assert.That(result, Is.Null);
        httpClientFactory.DidNotReceive().CreateClient(Arg.Any<string>());
    }

    [Test]
    public async Task GetValidAccessToken_TokenEndpointReturnsError_ReturnsNullWithoutSigningIn()
    {
        var expiredJwt = CreateJwt(timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-5));
        using var scope = CreateAuthenticatedContext(expiredJwt, "old-refresh-token", out var authService);
        httpContextAccessor.HttpContext.Returns(scope.HttpContext);

        using var handler = new StubHttpMessageHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("""{"error":"invalid_grant"}""", Encoding.UTF8, "application/json")
        }));
        using var httpClient = new HttpClient(handler);
        httpClientFactory.CreateClient(TokenService.TokenHttpClientName).Returns(httpClient);

        var result = await tokenService.GetValidAccessToken();

        Assert.That(result, Is.Null);
        await authService.DidNotReceive().SignInAsync(
            Arg.Any<HttpContext>(),
            Arg.Any<string?>(),
            Arg.Any<ClaimsPrincipal>(),
            Arg.Any<AuthenticationProperties?>());
    }

    [Test]
    public async Task SignOutUser_AuthenticatedUser_SignsOutCookieAndOidcSchemes()
    {
        var validJwt = CreateJwt(timeProvider.GetUtcNow().UtcDateTime.AddMinutes(5));
        using var scope = CreateAuthenticatedContext(validJwt, "refresh-token", out var authService);
        httpContextAccessor.HttpContext.Returns(scope.HttpContext);

        await tokenService.SignOutUser();

        await authService.Received(1).SignOutAsync(scope.HttpContext, CookieAuthenticationDefaults.AuthenticationScheme, Arg.Any<AuthenticationProperties?>());
        await authService.Received(1).SignOutAsync(scope.HttpContext, OpenIdConnectDefaults.AuthenticationScheme, Arg.Any<AuthenticationProperties?>());
    }

    private static string CreateJwt(DateTime expiresUtc)
    {
        var token = new JwtSecurityToken(
            issuer: "https://idp.example.test",
            audience: "client",
            notBefore: expiresUtc.AddHours(-1),
            expires: expiresUtc);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static AuthenticatedContextScope CreateAuthenticatedContext(string? accessToken, string? refreshToken, out IAuthenticationService authService)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, $"user-{Guid.NewGuid():N}")],
            CookieAuthenticationDefaults.AuthenticationScheme));

        var properties = new AuthenticationProperties();
        var tokens = new List<AuthenticationToken>();
        if (accessToken is not null)
        {
            tokens.Add(new AuthenticationToken { Name = OpenIdConnectParameterNames.AccessToken, Value = accessToken });
        }
        if (refreshToken is not null)
        {
            tokens.Add(new AuthenticationToken { Name = OpenIdConnectParameterNames.RefreshToken, Value = refreshToken });
        }
        properties.StoreTokens(tokens);

        var ticket = new AuthenticationTicket(user, properties, CookieAuthenticationDefaults.AuthenticationScheme);
        var authResult = AuthenticateResult.Success(ticket);

        var mockAuth = Substitute.For<IAuthenticationService>();
        mockAuth.AuthenticateAsync(Arg.Any<HttpContext>(), Arg.Any<string?>()).Returns(authResult);
        authService = mockAuth;

        var services = new ServiceCollection();
        services.AddSingleton(mockAuth);
        var provider = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            User = user,
            RequestServices = provider
        };

        return new AuthenticatedContextScope(httpContext, provider);
    }

    private sealed class AuthenticatedContextScope(DefaultHttpContext httpContext, ServiceProvider provider) : IDisposable
    {
        public DefaultHttpContext HttpContext { get; } = httpContext;

        public void Dispose() => provider.Dispose();
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return handler(request);
        }
    }
}
