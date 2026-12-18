using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Resource.Models.Export;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Exceptions;
using Bogus;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;
using Swiss.FCh.DocumentService.Client;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class WatchlistServiceTests
{
    private WatchlistService watchlistService;
    private IEntryRepository entryRepository;
    private IAuthorizationService authorizationService;
    private IMapper mapper;
    private IEnumerable<Entry> entries;
    private readonly IDocumentService documentService = Substitute.For<IDocumentService>();

    [SetUp]
    public void SetUp()
    {
        var faker = new Faker<Entry>();
        entries = Enumerable.Range(1, 4)
            .Select(i =>
            {
                var entry = faker.Generate();
                entry.Id = i;
                return entry;
            });

        mapper = Substitute.For<IMapper>();
        entryRepository = Substitute.For<IEntryRepository>();
        authorizationService = Substitute.For<IAuthorizationService>();
        mapper.Map<IEnumerable<WatchlistEntry>>(Arg.Any<object>())
            .Returns(callInfo =>
            {
                var source = callInfo.ArgAt<object>(0);
                if (source is IEnumerable<object> enumerable)
                {
                    var mapped = enumerable
                        .Select(_ => new WatchlistEntry { Value = null, Collection = null, Glossaries = null, AdminInfos = null })
                        .ToList();
                    return mapped;
                }

                return new List<WatchlistEntry>();
            });

        watchlistService = new WatchlistService(entryRepository, authorizationService, mapper, documentService);
    }

    [TearDown]
    public void TearDown()
    {
        documentService.ClearSubstitute();
        mapper.ClearSubstitute();
        entryRepository.ClearSubstitute();
        authorizationService.ClearSubstitute();
    }

    [Test]
    public async Task GetEntries_WhenNoneFound_ShouldReturnEmptyList()
    {
        entryRepository.GetByIdsForWatchlist(Arg.Any<IEnumerable<int>>()).Returns(new List<Entry>());
        var result = (await watchlistService.GetEntries(Array.Empty<int>())).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.Empty);
        }

        await entryRepository.Received(1).GetByIdsForWatchlist(Arg.Is<IEnumerable<int>>(Array.Empty<int>()));
        mapper.Received(0).Map<IEnumerable<WatchlistEntry>>(Arg.Any<object>());
    }

    private static readonly TestCaseData[] watchlistAccessCases =
    [
        new TestCaseData(new[] { 1, 2, 3 }, 3).SetArgDisplayNames("FullAccess"),
        new TestCaseData(new[] { 1, 2 }, 2).SetArgDisplayNames("PartialAccess"),
    ];

    [TestCaseSource(nameof(watchlistAccessCases))]
    public async Task GetEntries_WithAccess_ShouldReturnMappedAuthorizedWatchlistEntries(int[] authorizedIds, int expectedCount)
    {
        IEnumerable<int> requestedIds = null;
        authorizationService
            .CanAddToWatchList(Arg.Any<Entry>())
            .Returns(callInfo => authorizedIds.Contains(callInfo.ArgAt<Entry>(0).Id));
        entryRepository.GetByIdsForWatchlist(Arg.Do<IEnumerable<int>>(x => requestedIds = x)).Returns(entries);
        var result = (await watchlistService.GetEntries(new[] { 1, 2, 3 })).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.Not.Empty);
            Assert.That(result, Has.Count.EqualTo(expectedCount));
            Assert.That(requestedIds, Is.EquivalentTo(new[] { 1, 2, 3 }));
        }

        await entryRepository.Received(1).GetByIdsForWatchlist(Arg.Any<IEnumerable<int>>());
        mapper.Received(1).Map<IEnumerable<WatchlistEntry>>(Arg.Any<object>());
    }

    [Test]
    public async Task CreateExportPdf_WhenNoEntriesFound_ShouldThrowEntityNotFoundException()
    {
        IEnumerable<int> requestedIds = null;
        entryRepository.GetByIdsForExport(Arg.Do<IEnumerable<int>>(x => requestedIds = x)).Returns(new List<Entry>());

        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await watchlistService.CreateExportPdf(new[] { 1, 2, 3 }));
        Assert.That(requestedIds, Is.EquivalentTo(new[] { 1, 2, 3 }));
        await entryRepository.Received(1).GetByIdsForExport(Arg.Any<IEnumerable<int>>());
        await documentService.DidNotReceiveWithAnyArgs().CreatePdfFromTemplate(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<string>());
    }

    [Test]
    public async Task CreateExportPdf_WithExistingEntries_ShouldCreatePdf()
    {
        IEnumerable<int> requestedIds = null;
        entryRepository.GetByIdsForExport(Arg.Do<IEnumerable<int>>(x => requestedIds = x)).Returns(entries);
        mapper.Map<List<WatchlistExportEntry>>(Arg.Any<object>()).Returns(new List<WatchlistExportEntry>
        {
            new()
            {
                AdminInfos = null,
                AdminInfosKey = null,
                Collection = null,
                CommentKey = null,
                ConceptPositionKey = null,
                Created = null,
                CreatedBy = null,
                CreatedKey = null,
                Glossaries = null,
                GlossariesKey = null,
                Modified = null,
                ModifiedBy = null,
                ModifiedKey = null,
                Office = null,
                Picture = null,
                RelatedCollections = null,
                RelatedCollectionsKey = null,
                Reliability = null,
                Status = null,
                TermdatClassifications = null,
                Value = null
            }
        });

        await Assert.DoesNotThrowAsync(async () => await watchlistService.CreateExportPdf(new[] { 1, 2, 3 }));
        Assert.That(requestedIds, Is.EquivalentTo(new[] { 1, 2, 3 }));
        await entryRepository.Received(1).GetByIdsForExport(Arg.Any<IEnumerable<int>>());
        mapper.Received(1).Map<List<WatchlistExportEntry>>(Arg.Any<object>());
        await documentService.ReceivedWithAnyArgs(1).CreatePdfFromTemplate(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<string>());
    }
}
