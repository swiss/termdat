using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Bk.Termdat.Common.Api.Middleware;
using Bk.Termdat.Common.Resources;
using Bk.Termdat.CrossCutting.Exceptions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Update;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using NSubstitute;
using NSubstitute.ClearExtensions;

namespace Bk.Termdat.Common.Api.Tests.Middleware;

[TestFixture]
[SetCulture("de")]
internal class ExceptionMiddlewareTests
{
    private ExceptionMiddleware middleware = null!;

    private RequestDelegate next;
    private readonly ILogger<ExceptionMiddleware> logger = Substitute.For<ILogger<ExceptionMiddleware>>();
    private readonly HttpContext httpContext = Substitute.For<HttpContext>();

    [SetUp]
    public void SetUp()
    {
        next = _ => Task.CompletedTask;
    }

    [TearDown]
    public void TearDown()
    {
        httpContext.ClearSubstitute();
        logger.ClearSubstitute();
    }

    [Test]
    public async Task InvokeAsync_WithoutException_DoesNotLog()
    {
        middleware = new ExceptionMiddleware(next, false);
        await middleware.InvokeAsync(httpContext, logger);

        logger.DidNotReceiveWithAnyArgs().Log(
            Arg.Any<LogLevel>(),
            Arg.Any<EventId>(),
            Arg.Any<Arg.AnyType>(),
            Arg.Any<Exception?>(),
            Arg.Any<Func<Arg.AnyType, Exception?, string>>());
    }

    [Test]
    public async Task InvokeAsync_WithForbiddenException_CatchesExceptionAndForbids()
    {
        var authenticationService = Substitute.For<IAuthenticationService>();
        authenticationService.ForbidAsync(Arg.Any<HttpContext>(), Arg.Any<string>(), Arg.Any<AuthenticationProperties>())
            .Returns(Task.CompletedTask);

        var serviceProvider = Substitute.For<IServiceProvider>();
        serviceProvider.GetService(typeof(IAuthenticationService)).Returns(authenticationService);
        serviceProvider.GetService(typeof(ILoggerFactory)).Returns(Substitute.For<ILoggerFactory>());

        httpContext.RequestServices.Returns(serviceProvider);

        next = _ => Task.FromException(new ForbiddenException("SHOULD BE CATCHED"));
        middleware = new ExceptionMiddleware(next, false);

        await Assert.DoesNotThrowAsync(async () =>
        {
            await middleware.InvokeAsync(httpContext, logger);
        });

        await authenticationService.Received(1)
            .ForbidAsync(Arg.Is(httpContext), Arg.Any<string>(), Arg.Any<AuthenticationProperties>());
    }

    private static readonly TestCaseData[] objectResultExceptions =
    [
        new TestCaseData(new EntityNotFoundException("SHOULD BE CATCHED"), HttpStatusCode.NotFound)
            .SetArgDisplayNames(nameof(EntityNotFoundException), nameof(HttpStatusCode.NotFound)),
        new TestCaseData(new SearchTimeoutException("SHOULD BE CATCHED"), HttpStatusCode.GatewayTimeout)
            .SetArgDisplayNames(nameof(SearchTimeoutException), nameof(HttpStatusCode.GatewayTimeout)),
    ];

    [TestCaseSource(nameof(objectResultExceptions))]
    public async Task InvokeAsync_WithNotFoundOrSearchTimeoutException_CatchesExceptionAndReturnsStatusCode(
        Exception exception,
        HttpStatusCode expectedStatusCode)
    {
        var actionResultExecutor = Substitute.For<IActionResultExecutor<ObjectResult>>();
        actionResultExecutor.ExecuteAsync(Arg.Any<ActionContext>(), Arg.Any<ObjectResult>())
            .ReturnsForAnyArgs(Task.CompletedTask);

        await using var serviceProvider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(actionResultExecutor)
            .BuildServiceProvider();
        var context = new DefaultHttpContext
        {
            RequestServices = serviceProvider
        };

        next = _ => Task.FromException(exception);
        middleware = new ExceptionMiddleware(next, false);

        await Assert.DoesNotThrowAsync(async () =>
        {
            await middleware.InvokeAsync(context, logger);
        });
        await actionResultExecutor.Received(1).ExecuteAsync(
            Arg.Any<ActionContext>(),
            Arg.Is<ObjectResult>(x => x.StatusCode == (int)expectedStatusCode));
    }

    private static readonly TestCaseData[] badRequestExceptions =
    [
        new TestCaseData(new SearchException("SHOULD BE CATCHED")).SetArgDisplayNames(nameof(SearchException)),
        new TestCaseData(new BusinessValidationException(string.Empty, "SHOULD BE CATCHED")).SetArgDisplayNames(nameof(BusinessValidationException)),
        new TestCaseData(new CanNotBeChangedException("SHOULD BE CATCHED")).SetArgDisplayNames(nameof(CanNotBeChangedException)),
    ];

    [TestCaseSource(nameof(badRequestExceptions))]
    public async Task InvokeAsync_WithBadRequestException_CatchesExceptionAndInvokesInvalidModelStateResponseFactory(Exception exception)
    {
        var invalidModelStateResponseFactoryCalled = false;
        var apiBehaviorOptions = Substitute.For<IOptions<ApiBehaviorOptions>>();
        apiBehaviorOptions.Value.Returns(new ApiBehaviorOptions
        {
            InvalidModelStateResponseFactory = _ =>
            {
                invalidModelStateResponseFactoryCalled = true;
                return new NoContentResult();
            }
        });

        using var serviceProvider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(_ => apiBehaviorOptions)
            .BuildServiceProvider();
        var context = new DefaultHttpContext
        {
            RequestServices = serviceProvider
        };

        next = _ => Task.FromException(exception);
        middleware = new ExceptionMiddleware(next, false);

        await Assert.DoesNotThrowAsync(async () =>
        {
            await middleware.InvokeAsync(context, logger);
        });
        Assert.That(invalidModelStateResponseFactoryCalled, Is.True);
    }

    [Test]
    public async Task InvokeAsync_WithDbUpdateExceptionForUniqueViolation_CatchesException()
    {
        var invalidModelStateResponseFactoryCalled = false;
        var invalidModelStateError = string.Empty;
        var apiBehaviorOptions = Substitute.For<IOptions<ApiBehaviorOptions>>();
        apiBehaviorOptions.Value.Returns(new ApiBehaviorOptions
        {
            InvalidModelStateResponseFactory = actionContext =>
            {
                invalidModelStateError = actionContext.ModelState.Values.First().Errors.First().ErrorMessage;
                invalidModelStateResponseFactoryCalled = true;
                return new NoContentResult();
            }
        });

        using var serviceProvider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(_ => apiBehaviorOptions)
            .BuildServiceProvider();
        var context = new DefaultHttpContext
        {
            RequestServices = serviceProvider,
        };
        context.Response.Body = new MemoryStream();
        context.Request.Path = "/";

        next = _ => Task.FromException(new DbUpdateException("SHOULD BE CATCHED", new PostgresException("PostgresSql Exception", "hups", "really?", PostgresErrorCodes.UniqueViolation)));
        middleware = new ExceptionMiddleware(next, false);

        await Assert.DoesNotThrowAsync(async () =>
        {
            await middleware.InvokeAsync(context, logger);
        });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalidModelStateResponseFactoryCalled, Is.True);
            Assert.That(invalidModelStateError, Is.EqualTo(BackendTexts.UniqueConstraintViolation));
        }
    }

    private static readonly TestCaseData[] internalServerErrorExceptions =
    [
        CreateDbUpdateExceptionCase(PostgresErrorCodes.ActiveSqlTransaction, nameof(PostgresErrorCodes.ActiveSqlTransaction)),
        CreateDbUpdateExceptionCase(PostgresErrorCodes.CannotConnectNow, nameof(PostgresErrorCodes.CannotConnectNow)),
        CreateDbUpdateExceptionCase(PostgresErrorCodes.ConnectionFailure, nameof(PostgresErrorCodes.ConnectionFailure)),
        CreateDbUpdateExceptionCase(PostgresErrorCodes.DiskFull, nameof(PostgresErrorCodes.DiskFull)),
        CreateDbUpdateExceptionCase(PostgresErrorCodes.DivisionByZero, nameof(PostgresErrorCodes.DivisionByZero)),
        new TestCaseData(new ArgumentException("SHOULD CATCH THIS")).SetArgDisplayNames(nameof(ArgumentException)),
    ];

    private static TestCaseData CreateDbUpdateExceptionCase(string errorCode, string errorCodeName)
    {
        var npgsqlException = new PostgresException("PostgresSql Exception", "hups", "really?", errorCode);
        return new TestCaseData(new DbUpdateException("SHOULD BE CATCHED", npgsqlException))
            .SetArgDisplayNames($"{nameof(DbUpdateException)}.{errorCodeName}");
    }

    [TestCaseSource(nameof(internalServerErrorExceptions))]
    public async Task InvokeAsync_WithUnhandledException_CatchesExceptionAndReturnsInternalServerError(Exception exception)
    {
        var problemArrangement = ArrangeProblemDetailsServices();

        next = _ => Task.FromException(exception);
        middleware = new ExceptionMiddleware(next, false);

        await Assert.DoesNotThrowAsync(async () =>
        {
            await middleware.InvokeAsync(httpContext, logger);
        });

        await AssertInternalServerErrorExecutedAsync(problemArrangement);

        problemArrangement.ProblemDetailsFactory.Received(1).CreateProblemDetails(
            Arg.Is(httpContext),
            Arg.Is((int)HttpStatusCode.InternalServerError)
        );
    }

    private static readonly TestCaseData[] concurrencyExceptions =
    [
        new TestCaseData(new DbUpdateConcurrencyException(string.Empty, new List<IUpdateEntry> { Substitute.For<IUpdateEntry>() }))
            .SetArgDisplayNames(nameof(DbUpdateConcurrencyException)),
        new TestCaseData(new ConcurrencyException(new { }, new { })).SetArgDisplayNames(nameof(ConcurrencyException)),
    ];

    [TestCaseSource(nameof(concurrencyExceptions))]
    public async Task InvokeAsync_WithConcurrencyException_ReturnsConflict(Exception exception)
    {
        ObjectResult? executedResult = null;
        var objectResultExecutor = Substitute.For<IActionResultExecutor<ObjectResult>>();
        objectResultExecutor.ExecuteAsync(Arg.Any<ActionContext>(), Arg.Do<ObjectResult>(x => executedResult = x))
            .Returns(Task.CompletedTask);

        var serviceProvider = Substitute.For<IServiceProvider>();
        serviceProvider.GetService(typeof(IActionResultExecutor<ObjectResult>)).Returns(objectResultExecutor);

        httpContext.RequestServices.Returns(serviceProvider);
        httpContext.Request.RouteValues = new RouteValueDictionary { { "test", "test" } };

        next = _ => Task.FromException(exception);
        middleware = new ExceptionMiddleware(next, false);

        await Assert.DoesNotThrowAsync(async () =>
        {
            await middleware.InvokeAsync(httpContext, logger);
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(executedResult, Is.TypeOf<ConflictObjectResult>());
            Assert.That(executedResult?.StatusCode, Is.EqualTo((int)HttpStatusCode.Conflict));
        }

        await objectResultExecutor.Received(1).ExecuteAsync(Arg.Any<ActionContext>(), Arg.Any<ObjectResult>());
    }

    [Test]
    public async Task InvokeAsync_WithShowDetailsEnabled_IncludesErrorDetails()
    {
        var problemArrangement = ArrangeProblemDetailsServices();

        next = _ => Task.FromException(new ArgumentException("SHOULD CATCH THIS WITH DETAILS"));
        middleware = new ExceptionMiddleware(next, true);

        await Assert.DoesNotThrowAsync(async () =>
        {
            await middleware.InvokeAsync(httpContext, logger);
        });

        await AssertInternalServerErrorExecutedAsync(problemArrangement);

        problemArrangement.ProblemDetailsFactory.Received(1).CreateProblemDetails(
            Arg.Is(httpContext),
            Arg.Is((int)HttpStatusCode.InternalServerError),
            Arg.Is("SHOULD CATCH THIS WITH DETAILS"),
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<string>()
        );
    }

    private ProblemDetailsArrangement ArrangeProblemDetailsServices()
    {
        var problemArrangement = new ProblemDetailsArrangement
        {
            Details = Substitute.For<ProblemDetails>(),
            ProblemDetailsFactory = Substitute.For<ProblemDetailsFactory>(),
            ActionResultExecutor = Substitute.For<IActionResultExecutor<ObjectResult>>(),
        };
        problemArrangement.ActionResultExecutor
            .ExecuteAsync(Arg.Any<ActionContext>(), Arg.Do<ObjectResult>(x => problemArrangement.ExecutedResult = x))
            .Returns(Task.CompletedTask);
        problemArrangement.ProblemDetailsFactory
            .CreateProblemDetails(
                Arg.Any<HttpContext>(),
                Arg.Any<int?>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>())
            .ReturnsForAnyArgs(problemArrangement.Details);

        var serviceProvider = Substitute.For<IServiceProvider>();
        serviceProvider.GetService(typeof(IActionResultExecutor<ObjectResult>)).Returns(problemArrangement.ActionResultExecutor);
        serviceProvider.GetService(typeof(ProblemDetailsFactory)).Returns(problemArrangement.ProblemDetailsFactory);

        httpContext.RequestServices.Returns(serviceProvider);
        httpContext.Request.RouteValues = new RouteValueDictionary { { "test", "test" } };

        return problemArrangement;
    }

    private async Task AssertInternalServerErrorExecutedAsync(ProblemDetailsArrangement problemArrangement)
    {
        var executedResult = problemArrangement.ExecutedResult;
        Assert.That(executedResult, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(executedResult.StatusCode, Is.EqualTo((int)HttpStatusCode.InternalServerError));
            Assert.That(executedResult.Value, Is.SameAs(problemArrangement.Details));
        }

        await problemArrangement.ActionResultExecutor.Received(1).ExecuteAsync(
            Arg.Is<ActionContext>(x => x.HttpContext == httpContext),
            Arg.Any<ObjectResult>()
        );
    }

    private sealed class ProblemDetailsArrangement
    {
        public required ProblemDetails Details { get; init; }

        public required ProblemDetailsFactory ProblemDetailsFactory { get; init; }

        public required IActionResultExecutor<ObjectResult> ActionResultExecutor { get; init; }

        public ObjectResult? ExecutedResult { get; set; }
    }
}
