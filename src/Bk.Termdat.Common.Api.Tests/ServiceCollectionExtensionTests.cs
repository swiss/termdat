using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.CrossCutting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using TermdatAuthorizationOptions = Bk.Termdat.CrossCutting.Configuration.AuthorizationOptions;

namespace Bk.Termdat.Common.Api.Tests;

[TestFixture]
internal sealed class ServiceCollectionExtensionTests
{
    private static readonly TermdatAuthorizationOptions TestAuthOptions = new()
    {
        Allow = "allow",
        Admin = "admin",
        Writer = "writer",
        SuperUser = "superUser",
        SuperReader = "superReader",
    };

    [TestCase(AuthorizationPolicies.RequireAdminPolicy, new string[0], false)]
    [TestCase(AuthorizationPolicies.RequireAdminPolicy, new[] { "admin" }, false)]
    [TestCase(AuthorizationPolicies.RequireAdminPolicy, new[] { "allow" }, false)]
    [TestCase(AuthorizationPolicies.RequireAdminPolicy, new[] { "allow", "writer" }, false)]
    [TestCase(AuthorizationPolicies.RequireAdminPolicy, new[] { "allow", "admin" }, true)]
    [TestCase(AuthorizationPolicies.RequireWriterPolicy, new[] { "writer" }, false)]
    [TestCase(AuthorizationPolicies.RequireWriterPolicy, new[] { "allow", "admin" }, false)]
    [TestCase(AuthorizationPolicies.RequireWriterPolicy, new[] { "allow", "writer" }, true)]
    [TestCase(AuthorizationPolicies.RequireSuperUserPolicy, new[] { "superUser" }, false)]
    [TestCase(AuthorizationPolicies.RequireSuperUserPolicy, new[] { "allow", "superUser" }, true)]
    [TestCase(AuthorizationPolicies.RequireAdminOrWriterPolicy, new[] { "allow", "superUser" }, false)]
    [TestCase(AuthorizationPolicies.RequireAdminOrWriterPolicy, new[] { "allow", "admin" }, true)]
    [TestCase(AuthorizationPolicies.RequireAdminOrWriterPolicy, new[] { "allow", "writer" }, true)]
    [TestCase(AuthorizationPolicies.RequireAdminOrSuperUserPolicy, new[] { "allow", "writer" }, false)]
    [TestCase(AuthorizationPolicies.RequireAdminOrSuperUserPolicy, new[] { "allow", "admin" }, true)]
    [TestCase(AuthorizationPolicies.RequireAdminOrSuperUserPolicy, new[] { "allow", "superUser" }, true)]
    [TestCase(AuthorizationPolicies.RequireAdminOrWriterOrSuperUserPolicy, new[] { "allow", "superReader" }, false)]
    [TestCase(AuthorizationPolicies.RequireAdminOrWriterOrSuperUserPolicy, new[] { "allow", "superUser" }, true)]
    [TestCase(AuthorizationPolicies.RequireAdminOrWriterOrSuperUserOrSuperReaderPolicy, new[] { "superReader" }, false)]
    [TestCase(AuthorizationPolicies.RequireAdminOrWriterOrSuperUserOrSuperReaderPolicy, new[] { "allow" }, false)]
    [TestCase(AuthorizationPolicies.RequireAdminOrWriterOrSuperUserOrSuperReaderPolicy, new[] { "allow", "superReader" }, true)]
    public async Task AddTermdatAuthorizationPolicies_EvaluatesRoleRequirements(string policy, string[] roles, bool expectedSucceeded)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTermdatAuthorizationPolicies(TestAuthOptions);
        await using var provider = services.BuildServiceProvider();

        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var claims = new List<Claim>();
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, roles.Length > 0 ? "Test" : null));

        var result = await authorizationService.AuthorizeAsync(principal, null, policy);

        Assert.That(result.Succeeded, Is.EqualTo(expectedSucceeded));
    }

    [Test]
    public async Task AddAuthenticationWithJwtBearer_OnTokenValidated_AddsCollectionAndGlossaryClaims()
    {
        var userAccountRepository = Substitute.For<IUserAccountRepository>();
        userAccountRepository.GetDetailByEmail("user@example.test").Returns(new UserAccount
        {
            Email = "user@example.test",
            FirstName = "First",
            LastName = "Last",
            CreatedBy = "seed",
            ModifiedBy = "seed",
            AuthorizedCollections =
            [
                new Collection { Id = 10, Code = "C10", CreatedBy = "s", ModifiedBy = "s" },
                new Collection { Id = 20, Code = "C20", CreatedBy = "s", ModifiedBy = "s" },
            ],
            AuthorizedGlossaries =
            [
                new Glossary { Id = 30, Code = "G30", CreatedBy = "s", ModifiedBy = "s" },
            ],
        });

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(userAccountRepository);
        services.AddAuthenticationWithJwtBearer(new CrossCutting.Configuration.AuthenticationOptions
        {
            Url = "https://idp.example.test",
            ClientId = "termdat-api",
            IsHttps = true,
        });
        await using var provider = services.BuildServiceProvider();

        var jwtOptions = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Email, "user@example.test")], JwtBearerDefaults.AuthenticationScheme));
        var httpContext = new DefaultHttpContext { RequestServices = provider };
        var scheme = new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler));
        var tokenValidatedContext = new TokenValidatedContext(httpContext, scheme, jwtOptions) { Principal = principal };

        await jwtOptions.Events.OnTokenValidated(tokenValidatedContext);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(principal.FindFirstValue(CustomClaimTypes.CollectionIds), Is.EqualTo("10,20"));
            Assert.That(principal.FindFirstValue(CustomClaimTypes.GlossaryIds), Is.EqualTo("30"));
        }
    }

    [Test]
    public async Task AddAuthenticationWithJwtBearer_OnTokenValidatedWithoutEmail_SkipsRepositoryLookup()
    {
        var userAccountRepository = Substitute.For<IUserAccountRepository>();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(userAccountRepository);
        services.AddAuthenticationWithJwtBearer(new CrossCutting.Configuration.AuthenticationOptions
        {
            Url = "https://idp.example.test",
            ClientId = "termdat-api",
            IsHttps = false,
        });
        await using var provider = services.BuildServiceProvider();

        var jwtOptions = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(new ClaimsIdentity([], JwtBearerDefaults.AuthenticationScheme));
        var httpContext = new DefaultHttpContext { RequestServices = provider };
        var scheme = new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler));
        var tokenValidatedContext = new TokenValidatedContext(httpContext, scheme, jwtOptions) { Principal = principal };

        await jwtOptions.Events.OnTokenValidated(tokenValidatedContext);

        await userAccountRepository.DidNotReceive().GetDetailByEmail(Arg.Any<string>());
        Assert.That(principal.FindFirstValue(CustomClaimTypes.CollectionIds), Is.Null);
    }
}
