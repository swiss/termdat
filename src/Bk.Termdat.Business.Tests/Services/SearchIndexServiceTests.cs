using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bk.Termdat.Business.Domain.Projections;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Services;
using Bk.Termdat.CrossCutting.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class SearchIndexServiceTests
{
    private const int defaultPageSize = 5000;

    private static readonly TestCaseData[] pageSizeCases =
    [
        new TestCaseData(15000, 15000).SetArgDisplayNames("ConfiguredPageSize"),
        new TestCaseData(0, defaultPageSize).SetArgDisplayNames("MissingPageSize"),
    ];

    private SearchIndexService searchIndexService;
    private IOptions<SearchOptions> searchOptionsAccessor;
    private readonly IEntryRepository entryRepository = Substitute.For<IEntryRepository>();
    private readonly ISearchRepository searchRepository = Substitute.For<ISearchRepository>();

    [SetUp]
    public void SetUp()
    {
        searchOptionsAccessor = Substitute.For<IOptions<SearchOptions>>();

        searchIndexService = new SearchIndexService(entryRepository,
            searchRepository, Substitute.For<ILogger<SearchIndexService>>(), searchOptionsAccessor);
    }

    [TearDown]
    public void TearDown()
    {
        entryRepository.ClearSubstitute();
        searchRepository.ClearSubstitute();
    }

    [TestCaseSource(nameof(pageSizeCases))]
    public async Task CreateIndex_WithIndexPageSizeOption_CallsRepositoryFunctionsWithExpectedPageSize(
        int configuredPageSize,
        int expectedPageSize)
    {
        searchOptionsAccessor.Value.Returns(new SearchOptions
        {
            PreferredEntrySequenceId = "1",
            IndexPageSize = configuredPageSize,
        });

        var moreIndexEntries = new List<IndexEntry>
        {
            new() { EntryId = 41 },
            new() { EntryId = 42 },
            new() { EntryId = 43 }
        }.ToAsyncEnumerable();
        // ReSharper disable PossibleMultipleEnumeration
        entryRepository.GetPageForIndex(0, expectedPageSize).ReturnsForAnyArgs(moreIndexEntries);

        await searchIndexService.CreateIndex(CancellationToken.None);

#pragma warning disable 4014
        entryRepository.Received().GetPageForIndex(0, expectedPageSize);
#pragma warning restore 4014
        await searchRepository.Received().ImportEntries(moreIndexEntries, CancellationToken.None);
        // ReSharper restore PossibleMultipleEnumeration
    }
}
