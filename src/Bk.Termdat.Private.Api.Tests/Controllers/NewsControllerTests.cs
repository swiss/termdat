using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.Common.Api;
using Bk.Termdat.CrossCutting.Configuration;
using Bk.Termdat.Private.Api.Controllers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NUnit.Framework;

namespace Bk.Termdat.Private.Api.Tests.Controllers;

[TestFixture]
internal sealed class NewsControllerTests
{
    private const string TestScheme = "Test";
    private const string RolesHeader = "X-Test-Roles";

    private ServiceProvider serviceProvider;
    private INewsService newsService;
    private RequestDelegate pipeline;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        newsService = Substitute.For<INewsService>();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_ => new DiagnosticListener("Test"));
        services.AddSingleton(newsService);
        services.AddControllers().AddApplicationPart(typeof(NewsController).Assembly);
        services.AddAuthentication(TestScheme).AddScheme<AuthenticationSchemeOptions, HeaderRolesAuthenticationHandler>(TestScheme, null);
        services.AddTermdatAuthorizationPolicies(new AuthorizationOptions
        {
            Allow = "allow",
            Admin = "admin",
            Writer = "writer",
            SuperUser = "superUser",
            SuperReader = "superReader",
        });
        serviceProvider = services.BuildServiceProvider();

        var app = new ApplicationBuilder(serviceProvider);
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints => endpoints.MapControllers());
        pipeline = app.Build();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await serviceProvider.DisposeAsync();
    }

    [SetUp]
    public void SetUp()
    {
        newsService.ClearReceivedCalls();
    }

    [Test]
    public async Task GetAllActive_AnonymousRequest_ReturnsOk()
    {
        newsService.GetAllActive().Returns([new NewsItemSummary { Id = 1, Title = "Hello", Text = "World", CreatedBy = "seed", ModifiedBy = "seed" }]);

        var context = await SendAsync(HttpMethods.Get, "/api/news/active", roles: null);

        Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status200OK));
        await newsService.Received(1).GetAllActive();
    }

    [TestCase(null, StatusCodes.Status401Unauthorized)]
    [TestCase("admin", StatusCodes.Status403Forbidden)]
    [TestCase("allow,writer", StatusCodes.Status403Forbidden)]
    [TestCase("allow,superUser", StatusCodes.Status403Forbidden)]
    [TestCase("allow,admin", StatusCodes.Status200OK)]
    public async Task GetAll_WithRoles_EnforcesRequireAdminPolicy(string? roles, int expectedStatusCode)
    {
        newsService.GetAll().Returns([]);

        var context = await SendAsync(HttpMethods.Get, "/api/news", roles);

        Assert.That(context.Response.StatusCode, Is.EqualTo(expectedStatusCode));
    }

    [TestCase("PUT", "/api/news/5/move-up")]
    [TestCase("PUT", "/api/news/5/move-down")]
    [TestCase("DELETE", "/api/news/5")]
    public async Task AdminMutationEndpoints_WithoutAdminRole_ReturnsForbidden(string method, string path)
    {
        var context = await SendAsync(method, path, "allow,writer");

        Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
    }

    [Test]
    public async Task Update_WithMismatchedRouteAndBodyId_ReturnsBadRequest()
    {
        var controller = new NewsController(newsService);
        var update = new NewsItemUpdate
        {
            Id = 99,
            TitleDe = "DE",
            TitleFr = "FR",
            TitleEn = "EN",
            TitleIt = "IT",
            TitleRm = "RM",
            TextDe = "DE",
            TextFr = "FR",
            TextEn = "EN",
            TextIt = "IT",
            TextRm = "RM",
        };

        var result = await controller.Update(5, update);

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
        await newsService.DidNotReceive().Update(Arg.Any<NewsItemUpdate>());
    }

    [Test]
    public async Task Update_WithNullBody_ReturnsBadRequest()
    {
        var controller = new NewsController(newsService);

        var result = await controller.Update(5, null!);

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
    }

    [Test]
    public async Task Create_WithNullBody_ReturnsBadRequest()
    {
        var controller = new NewsController(newsService);

        var result = await controller.Create(null!);

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
    }

    [Test]
    public async Task Delete_AsAdmin_CallsServiceAndReturnsOk()
    {
        var context = await SendAsync(HttpMethods.Delete, "/api/news/7", "allow,admin");

        Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status200OK));
        await newsService.Received(1).Delete(7);
    }

    [Test]
    public async Task MoveUpAndMoveDown_AsAdmin_CallsServiceAndReturnsOk()
    {
        var upContext = await SendAsync(HttpMethods.Put, "/api/news/3/move-up", "allow,admin");
        var downContext = await SendAsync(HttpMethods.Put, "/api/news/4/move-down", "allow,admin");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(upContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status200OK));
            Assert.That(downContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status200OK));
        }
        await newsService.Received(1).MoveItemUp(3);
        await newsService.Received(1).MoveItemDown(4);
    }

    private async Task<DefaultHttpContext> SendAsync(string method, string path, string? roles, object? body = null)
    {
        using var scope = serviceProvider.CreateScope();
        var context = new DefaultHttpContext
        {
            RequestServices = scope.ServiceProvider,
            Response = { Body = new MemoryStream() }
        };
        context.Request.Method = method;
        context.Request.Path = path;
        if (roles is not null)
        {
            context.Request.Headers[RolesHeader] = roles;
        }
        if (body is not null)
        {
            var json = JsonSerializer.Serialize(body);
            context.Request.ContentType = "application/json";
            context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(json));
        }

        await pipeline(context);
        return context;
    }

#pragma warning disable CA1812 // Instantiated by ASP.NET Core authentication DI.
    private sealed class HeaderRolesAuthenticationHandler(
#pragma warning restore CA1812
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(RolesHeader, out var headerValues))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = headerValues.ToString()
                .Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries)
                .Select(role => new Claim(ClaimTypes.Role, role));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, TestScheme));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, TestScheme)));
        }
    }
}
