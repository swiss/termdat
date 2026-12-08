using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.Private.Api.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NUnit.Framework;

namespace Bk.Termdat.Private.Api.Tests.Controllers;

[TestFixture]
internal class WatchlistControllerTests
{
    private WatchlistController watchlistController;
    private IWatchlistService watchlistService;
    private IExcelDataService excelDataService;

    [SetUp]
    public void SetUp()
    {
        watchlistService = Substitute.For<IWatchlistService>();
        excelDataService = Substitute.For<IExcelDataService>();

        watchlistController = new WatchlistController(
            watchlistService,
            excelDataService,
            Substitute.For<ILogger<WatchlistController>>());
    }

    [Test]
    public async Task GetEntries_WithNullQuery_ShouldReturnBadRequest()
    {
        var result = await watchlistController.GetEntries(null!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<BadRequestResult>());
        }
    }

    [Test]
    public async Task GetEntries_WithValidData_ShouldGetWatchlistEntries()
    {
        List<WatchlistEntry> entries = [new WatchlistEntry { AdminInfos = null!, Collection = null!, Glossaries = null! }];
        IEnumerable<int>? capturedEntryIds = null;
        watchlistService.GetEntries(Arg.Do<IEnumerable<int>>(ids => capturedEntryIds = ids)).Returns(entries);

        var result = await watchlistController.GetEntries(new WatchlistQuery { EntryIds = new[] { 1, 2, 3, 4 } });

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(entries));
            Assert.That(capturedEntryIds, Is.EqualTo(new[] { 1, 2, 3, 4 }));
        }

        await watchlistService.Received(1).GetEntries(Arg.Any<IEnumerable<int>>());
    }

    private static readonly TestCaseData[] invalidExportQueries =
    [
        new TestCaseData((WatchlistQuery?)null).SetArgDisplayNames("NullQuery"),
        new TestCaseData(new WatchlistQuery { EntryIds = [] }).SetArgDisplayNames("EmptyEntryIds"),
    ];

    [TestCaseSource(nameof(invalidExportQueries))]
    public async Task ExportPdf_WithInvalidQuery_ShouldReturnBadRequest(WatchlistQuery? query)
    {
        var result = await watchlistController.ExportPdf(query!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<BadRequestResult>());
        }

        await watchlistService.DidNotReceive().CreateExportPdf(Arg.Any<IEnumerable<int>>());
    }

    [Test]
    public async Task ExportPdf_WithValidData_ShouldTriggerExportAndReturnFileResult()
    {
        IEnumerable<int>? capturedEntryIds = null;
        watchlistService.CreateExportPdf(Arg.Do<IEnumerable<int>>(ids => capturedEntryIds = ids))
            .Returns(new MemoryStream());

        var result = await watchlistController.ExportPdf(new WatchlistQuery { EntryIds = [42, 666] });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.InstanceOf<FileResult>());
            Assert.That(capturedEntryIds, Is.EqualTo(new[] { 42, 666 }));
        }

        await watchlistService.Received(1).CreateExportPdf(Arg.Any<IEnumerable<int>>());
    }

    [TestCaseSource(nameof(invalidExportQueries))]
    public async Task ExportXlsx_WithInvalidQuery_ShouldReturnBadRequest(WatchlistQuery? query)
    {
        var result = await watchlistController.ExportXlsx(query!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<BadRequestResult>());
        }

        await excelDataService.DidNotReceive().CreateExport(Arg.Any<IReadOnlyList<int>>());
    }

    [Test]
    public async Task ExportXlsx_WithValidData_ShouldReturnFileWithCorrectProperties()
    {
        const string expectedFileName = "Export-20251111-111100.xlsx";
        var expectedStream = new MemoryStream();
        IReadOnlyList<int>? capturedEntryIds = null;
        excelDataService.CreateExport(Arg.Do<IReadOnlyList<int>>(ids => capturedEntryIds = ids))
            .Returns((expectedFileName, expectedStream));

        var result = await watchlistController.ExportXlsx(new WatchlistQuery { EntryIds = [42, 666] });

        Assert.That(result, Is.Not.Null);
        var fileResult = result as FileStreamResult;
        Assert.That(fileResult, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(fileResult.FileDownloadName, Is.EqualTo(expectedFileName));
            Assert.That(fileResult.ContentType, Is.EqualTo("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"));
            Assert.That(fileResult.FileStream, Is.EqualTo(expectedStream));
            Assert.That(capturedEntryIds, Is.EqualTo(new[] { 42, 666 }));
        }

        await excelDataService.Received(1).CreateExport(Arg.Any<IReadOnlyList<int>>());
    }
}
