using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.Private.Api.Controllers;
using Bk.Termdat.Private.Api.HostedServices;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Private.Api.Tests.Controllers;

[TestFixture]
internal class FilesControllerTests
{
    private FilesController filesController;
    private IFileImportService fileImportService;
    private IBackgroundTaskQueue backgroundTaskQueue;
    private IIdentityService identityService;
    private IAuthorizationService authorizationService;
    private IFormFile file;

    [SetUp]
    public void Setup()
    {
        fileImportService = Substitute.For<IFileImportService>();
        backgroundTaskQueue = Substitute.For<IBackgroundTaskQueue>();
        identityService = Substitute.For<IIdentityService>();
        authorizationService = Substitute.For<IAuthorizationService>();
        file = Substitute.For<IFormFile>();

        filesController = new FilesController(
            fileImportService,
            backgroundTaskQueue,
            new NullLogger<FilesController>(),
            identityService,
            authorizationService);
    }

    private static readonly TestCaseData[] validImportFiles =
    [
        new TestCaseData(new Func<object>(() => new XDocument()), "file.tbx", "tbx", "TBX-Import-")
            .SetArgDisplayNames("Tbx"),
        new TestCaseData(new Func<object>(() => new XLWorkbook()), "file.xlsx", "xlsx", "XLSX-Import-")
            .SetArgDisplayNames("Excel"),
    ];

    [TestCaseSource(nameof(validImportFiles))]
    public async Task Import_WithValidImportRequestData_ShouldReturnOkResult(
        Func<object> createDocument,
        string fileName,
        string fileType,
        string expectedAdminInfoCodePrefix)
    {
        var document = createDocument();
        using var disposableDocument = document as IDisposable;
        var importRequest = new FileImportRequest
        {
            File = file,
            EntryOffice = 1,
            EntryCollection = 2,
            Status = Status.InProgress,
            Reliability = Reliability.FirstDraft,
            SubjectIds = new List<int>(0),
            DomainIds = new List<int>(0),
            Comment = "A"
        };
        identityService.GetCurrentEmail().Returns("A");
        file.FileName.Returns(fileName);
        fileImportService.IsFileValid(file).Returns((true, null!, document, fileType));

        var queue = new BackgroundTaskQueue(capacity: 2);
        var controllerWithQueue = new FilesController(
            fileImportService,
            queue,
            new NullLogger<FilesController>(),
            identityService,
            authorizationService);

        var result = await controllerWithQueue.Import(importRequest);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        var importResponse = response.Value as FileImportResponse;
        Assert.That(importResponse, Is.Not.Null);
        Assert.That(importResponse.AdminInfoCode, Does.StartWith(expectedAdminInfoCodePrefix));

        var queuedWorkItem = await queue.DequeueBackgroundWorkItemAsync(CancellationToken.None);

        var scopedImportService = Substitute.For<IFileImportService>();
        var authProvider = new OverrideableAuthorizationServiceProvider(null!);
        var idProvider = new OverrideableIdentityServiceProvider(null!);
        var services = new ServiceCollection();
        services.AddSingleton<ILogger<QueuedBackgroundService>>(NullLogger<QueuedBackgroundService>.Instance);
        services.AddScoped(_ => authProvider);
        services.AddScoped(_ => idProvider);
        services.AddScoped(_ => scopedImportService);
        await using var provider = services.BuildServiceProvider();

        await queuedWorkItem(CancellationToken.None, provider);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(authProvider.Provider, Is.Not.Null);
            Assert.That(idProvider.Provider, Is.Not.Null);
        }
        await scopedImportService.Received(1).ImportDocument(
            document,
            fileType,
            importResponse.AdminInfoCode,
            "A",
            importRequest.EntryOffice,
            importRequest.EntryCollection,
            importRequest.Status,
            importRequest.Reliability,
            importRequest.SubjectIds,
            importRequest.DomainIds,
            importRequest.GlossaryIds,
            importRequest.AdminInfos,
            importRequest.Comment);
    }

    [Test]
    public async Task Import_WithInvalidFile_ShouldReturnBadRequestWithInvalidFileMessage()
    {
        identityService.GetCurrentEmail().Returns("A");
        file.FileName.Returns("file.xyz");
        var request = new FileImportRequest { SubjectIds = null!, File = file };
        fileImportService.IsFileValid(file)
            .Returns((false, new List<KeyValuePair<string, string>> { new("A", "B") }, null, null));

        var result = await filesController.Import(request);

        var response = result as BadRequestObjectResult;
        Assert.That(response, Is.Not.Null);
        var validationProblemDetails = response.Value as ValidationProblemDetails;
        Assert.That(validationProblemDetails, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(validationProblemDetails.Errors.First().Key, Is.EqualTo("A"));
            Assert.That(validationProblemDetails.Errors.First().Value.First(), Is.EqualTo("B"));
        }
        await backgroundTaskQueue.DidNotReceive()
            .QueueBackgroundWorkItemAsync(Arg.Any<Func<CancellationToken, IServiceProvider, Task>>());
    }

    [Test]
    public async Task Import_WithInvalidProcessingUser_ShouldReturnBadRequest()
    {
        identityService.GetCurrentEmail().Returns("");

        var result = await filesController.Import(new FileImportRequest
        {
            File = null!,
            SubjectIds = null!
        });

        var response = result as BadRequestObjectResult;
        Assert.That(response, Is.Not.Null);
        var validationProblemDetails = response.Value as ValidationProblemDetails;
        Assert.That(validationProblemDetails, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(validationProblemDetails.Errors.First().Key, Is.EqualTo("UnexpectedError"));
            Assert.That(validationProblemDetails.Errors.First().Value.First(),
                Is.EqualTo("Current user email is not available"));
        }
        await backgroundTaskQueue.DidNotReceive()
            .QueueBackgroundWorkItemAsync(Arg.Any<Func<CancellationToken, IServiceProvider, Task>>());
    }

    [Test]
    public async Task Import_WithUnexpectedError_ShouldReturnBadRequest()
    {
        identityService.GetCurrentEmail().Returns("A");
        file.FileName.Returns("file.tbx");
        fileImportService.IsFileValid(file).Throws(new ArgumentException("test"));
        var request = new FileImportRequest { SubjectIds = null!, File = file };

        var result = await filesController.Import(request);

        var response = result as BadRequestObjectResult;
        Assert.That(response, Is.Not.Null);
        var validationProblemDetails = response.Value as ValidationProblemDetails;
        Assert.That(validationProblemDetails, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(validationProblemDetails.Errors.First().Key, Is.EqualTo("UnexpectedError"));
            Assert.That(validationProblemDetails.Errors.First().Value.First(),
                Is.EqualTo("Unexpected error during import task creation attempt"));
        }
        await backgroundTaskQueue.DidNotReceive()
            .QueueBackgroundWorkItemAsync(Arg.Any<Func<CancellationToken, IServiceProvider, Task>>());
    }
}
