using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Bk.Termdat.CrossCutting.Exceptions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.AspNetCore;
using Serilog.Core;
using Serilog.Events;

namespace Bk.Termdat.Common.Api.Tests;

[TestFixture]
internal class ApplicationBuilderExtensionsTests
{
    private const string RequestLogTemplatePrefix = "HTTP {RequestMethod} {RequestPath} responded {StatusCode}";

    private CollectingSink sink;
    private Logger logger;
    private ServiceProvider serviceProvider;
    private RequestDelegate pipeline;
    private Exception? exceptionToThrow;

    [SetUp]
    public void SetUp()
    {
        sink = new CollectingSink();
        logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .WriteTo.Sink(sink)
            .CreateLogger();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSerilog(logger);
        services.Configure<RequestLoggingOptions>(options => options.Logger = logger);
        services.AddControllers();
        serviceProvider = services.BuildServiceProvider();

        var app = new ApplicationBuilder(serviceProvider);
        app.UseRequestLoggingWithExceptionHandling(showErrorDetails: false);
        app.Run(_ => throw exceptionToThrow ?? new InvalidOperationException("The test did not set exceptionToThrow."));
        pipeline = app.Build();
    }

    [TearDown]
    public async Task TearDown()
    {
        await serviceProvider.DisposeAsync();
        await logger.DisposeAsync();
    }

    [Test]
    public async Task UseRequestLoggingWithExceptionHandling_HandledSearchException_LogsBadRequestWithoutError()
    {
        exceptionToThrow = new SearchException("Your query cannot be processed");

        var context = await InvokePipeline();

        var requestLog = GetRequestLog();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
            Assert.That(requestLog.Level, Is.EqualTo(LogEventLevel.Information));
            Assert.That(requestLog.Exception, Is.Null);
            Assert.That(sink.Events.Where(e => e.Level >= LogEventLevel.Error), Is.Empty);
        }
    }

    [Test]
    public async Task UseRequestLoggingWithExceptionHandling_UnhandledException_LogsInternalServerErrorAsError()
    {
        exceptionToThrow = new InvalidOperationException("Unexpected");

        var context = await InvokePipeline();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError));
            Assert.That(GetRequestLog().Level, Is.EqualTo(LogEventLevel.Error));
        }
    }

    private async Task<HttpContext> InvokePipeline()
    {
        var context = new DefaultHttpContext { RequestServices = serviceProvider };
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/v2/Search";
        context.Response.Body = new MemoryStream();

        await pipeline(context);

        return context;
    }

    private LogEvent GetRequestLog()
    {
        return sink.Events.Single(e => e.MessageTemplate.Text.StartsWith(RequestLogTemplatePrefix, StringComparison.Ordinal));
    }

    private sealed class CollectingSink : ILogEventSink
    {
        private readonly List<LogEvent> events = [];

        public IReadOnlyList<LogEvent> Events => events;

        public void Emit(LogEvent logEvent) => events.Add(logEvent);
    }
}
