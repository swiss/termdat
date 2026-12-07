using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Common.Api;
using Bk.Termdat.CrossCutting.Configuration;
using Bk.Termdat.Private.Api.Controllers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Swiss.FCh.Utils.Extensions;

namespace Bk.Termdat.Private.Api.Tests.Controllers;

[TestFixture]
internal class ConfigsControllerTests
{
    private const string FroalaKey = "secret-froala-key";
    private const string TestScheme = "Test";
    private const string RolesHeader = "X-Test-Roles";
    private static readonly JsonSerializerOptions CamelCaseJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private ServiceProvider serviceProvider;
    private ConfigsController controller;
    private RequestDelegate pipeline;

    [SetUp]
    public void SetUp()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Frontend:IsProduction"] = "true",
                ["Frontend:RequestAccessLink"] = "https://request-access",
                ["Frontend:MyAccount"] = "https://my-account",
                ["Frontend:AppUrl"] = "https://termdat",
                ["Frontend:Roles:Allow"] = "allow",
                ["Frontend:Roles:Admin"] = "admin",
                ["Frontend:Roles:Writer"] = "writer",
                ["Frontend:Roles:SuperUser"] = "superUser",
                ["Frontend:Roles:SuperReader"] = "superReader",
                ["Frontend:DefaultOfficeId"] = "1",
                ["Frontend:DefaultCollectionId"] = "2",
                ["Frontend:FeedbackEmail"] = "feedback@termdat",
                ["Frontend:Analytics:Enabled"] = "false",
                ["Frontend:Analytics:TrackerUrl"] = "https://tracker",
                ["Frontend:Analytics:ContainerUrl"] = "https://container",
                ["Frontend:FroalaKey"] = FroalaKey,
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_ => new DiagnosticListener("Test"));
        services.AddValidatedOptions<FrontendOptions>(configuration, FrontendOptions.SectionKey);
        services.AddValidatedOptions<FroalaOptions>(configuration, FroalaOptions.SectionKey);
        services.AddControllers().AddApplicationPart(typeof(ConfigsController).Assembly);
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

        controller = new ConfigsController();

        var app = new ApplicationBuilder(serviceProvider);
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints => endpoints.MapControllers());
        pipeline = app.Build();
    }

    [TearDown]
    public async Task TearDown()
    {
        await serviceProvider.DisposeAsync();
    }

    [Test]
    public async Task GetFrontendOptions_WithFroalaKeyConfigured_DoesNotExposeFroalaKey()
    {
        var result = await controller.GetFrontendOptions(serviceProvider.GetRequiredService<IOptions<FrontendOptions>>()) as OkObjectResult;

        Assert.That(result, Is.Not.Null);
        var json = JsonSerializer.Serialize(result.Value, CamelCaseJson);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(json, Does.Contain("\"appUrl\":\"https://termdat\""));
            Assert.That(json, Does.Not.Contain("froalaKey"));
            Assert.That(json, Does.Not.Contain(FroalaKey));
        }
    }

    [Test]
    public void GetFroalaConfig_WithFrontendFroalaKeyConfigured_ReturnsFroalaKey()
    {
        var result = controller.GetFroalaConfig(serviceProvider.GetRequiredService<IOptions<FroalaOptions>>()).Result as OkObjectResult;

        Assert.That(result, Is.Not.Null);
        Assert.That((result.Value as FroalaConfig)?.Key, Is.EqualTo(FroalaKey));
    }

    [Test]
    public async Task GetFrontendOptions_Anonymous_ReturnsOk()
    {
        var statusCode = await GetStatusCode("/api/configs/frontend", roles: null);

        Assert.That(statusCode, Is.EqualTo(StatusCodes.Status200OK));
    }

    [TestCase(null, StatusCodes.Status401Unauthorized)]
    [TestCase("allow,writer", StatusCodes.Status403Forbidden)]
    [TestCase("admin", StatusCodes.Status403Forbidden)]
    [TestCase("allow,admin", StatusCodes.Status200OK)]
    public async Task GetFroalaConfig_WithRoles_ReturnsStatusCode(string? roles, int expectedStatusCode)
    {
        var statusCode = await GetStatusCode("/api/configs/froala", roles);

        Assert.That(statusCode, Is.EqualTo(expectedStatusCode));
    }

    private async Task<int> GetStatusCode(string path, string? roles)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        if (roles is not null)
        {
            context.Request.Headers[RolesHeader] = roles;
        }

        await pipeline(context);

        return context.Response.StatusCode;
    }

#pragma warning disable CA1812 // Instantiated by the authentication middleware
    private sealed class HeaderRolesAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public HeaderRolesAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(RolesHeader, out var roles))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = roles.ToString().Split(',').Select(role => new Claim(ClaimTypes.Role, role));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
        }
    }
#pragma warning restore CA1812
}
