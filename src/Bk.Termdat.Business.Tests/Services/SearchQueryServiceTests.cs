using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Clients;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Exceptions;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;
using Status = Bk.Termdat.Business.Resource.Models.Status;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class SearchQueryServiceTests
{
    private SearchQueryService searchService;
    private readonly ISearchApiClient searchApiClient = Substitute.For<ISearchApiClient>();
    private readonly IEntryRepository entryRepository = Substitute.For<IEntryRepository>();
    private readonly ISearchStatisticService searchStatisticService = Substitute.For<ISearchStatisticService>();
    private readonly IAuthorizationService authorizationService = Substitute.For<IAuthorizationService>();
    private readonly IEntryNotePatternService entryNotePatternService = Substitute.For<IEntryNotePatternService>();
    private readonly IMapper mapper = Substitute.For<IMapper>();
    private SearchResult searchResult;
    private SearchResult emptySearchResult;
    private SearchFilterParameter searchFilterParameter;

    [SetUp]
    public void SetUp()
    {
        searchApiClient.ClearSubstitute();
        entryRepository.ClearSubstitute();
        mapper.ClearSubstitute();
        authorizationService.ClearSubstitute();

        searchResult = new SearchResult
        {
            EntryIds = [21, 22, 23],
            TotalEntryCount = 3,
        };

        emptySearchResult = new SearchResult
        {
            EntryIds = [],
            TotalEntryCount = 0,
        };

        searchFilterParameter = new SearchFilterParameter
        {
            Phrase = "Search"
        };

        searchApiClient.Search(null, null).ReturnsForAnyArgs(searchResult);
        mapper.Map<SearchFilterParameter>(Arg.Any<SearchQuery>()).Returns(searchFilterParameter);

        searchService = new SearchQueryService(searchApiClient, entryRepository, mapper, searchStatisticService, authorizationService, entryNotePatternService);
    }

    [TestCase("test", null, null, 0, 10)]
    [TestCase("test", new[] { 6 }, null, 10, 10)]
    [TestCase("test", new[] { 6 }, new[] { 7 }, 10, 10)]
    public async Task Search_WithQuery_CallsRepositoryFunctions(
        string searchPhrase,
        int[] languageIds = null,
        int[] targetLanguageIds = null,
        int pageIndex = 0,
        int pageSize = 100)
    {
        var query = new SearchQuery
        {
            Phrase = searchPhrase,
            SourceLanguageIds = languageIds,
            TargetLanguageIds = targetLanguageIds,
            PageIndex = pageIndex,
            PageSize = pageSize
        };

        await searchService.Search(query);
        await entryRepository.Received().GetByIdsForSearchResults(searchResult.EntryIds);
    }

    [Test]
    public async Task Search_WhenCalledWithTooManyEntryIdsForWriter_ThrowsException()
    {
        var entryIds = GetSeparatedEntryNumbers();
        var entryIdsArray = entryIds.Split(",");
        var allIdsAsNumbers = Array.ConvertAll(entryIdsArray, int.Parse);

        searchFilterParameter.EntryIds = allIdsAsNumbers;

        mapper.Map<SearchFilterParameter>(Arg.Any<SearchQuery>()).Returns(searchFilterParameter);

        authorizationService.IsAdmin().Returns(false);
        authorizationService.IsSuperUser().Returns(false);
        authorizationService.IsWriter().Returns(true);

        var query = new SearchQuery { EntryIds = entryIds };

        await Assert.ThrowsAsync<SearchException>(() => searchService.Search(query));
    }

    [Test]
    public async Task Search_WhenCalledWithALotOfEntryIdsForSuperUser_DoesNotThrow()
    {
        var entryIds = GetSeparatedEntryNumbers();
        var entryIdsArray = entryIds.Split(",");
        var allIdsAsNumbers = Array.ConvertAll(entryIdsArray, int.Parse);

        searchFilterParameter.EntryIds = allIdsAsNumbers;

        authorizationService.IsAdmin().Returns(false);
        authorizationService.IsSuperUser().Returns(true);
        authorizationService.IsWriter().Returns(false);

        var query = new SearchQuery { EntryIds = entryIds };

        await searchService.Search(query);
        await entryRepository.Received().GetByIdsForSearchResults(Arg.Any<int[]>());
    }

    private static readonly TestCaseData[] adminOrWriterOrSuperReaderRoles =
    [
        new TestCaseData((Action<IAuthorizationService>)(service => service.IsAdmin().Returns(true))).SetArgDisplayNames("Admin"),
        new TestCaseData((Action<IAuthorizationService>)(service => service.IsWriter().Returns(true))).SetArgDisplayNames("Writer"),
        new TestCaseData((Action<IAuthorizationService>)(service => service.IsSuperReader().Returns(true))).SetArgDisplayNames("SuperReader"),
    ];

    [TestCaseSource(nameof(adminOrWriterOrSuperReaderRoles))]
    public async Task Search_AsAdminOrWriterOrSuperReader_CallsRepositoryFunctions(Action<IAuthorizationService> grantRole)
    {
        grantRole(authorizationService);

        var query = GenerateSearchQuery();
        await searchService.Search(query);
        await entryRepository.Received().GetByIdsForSearchResultsAdminOrWriterOrSuperReader(searchResult.EntryIds);
    }

    [Test]
    public async Task Search_AsUnauthenticatedWithUnauthenticatedQuery_CallsRepositoryFunctions()
    {
        authorizationService.IsAdmin().Returns(false);
        authorizationService.IsSuperUser().Returns(false);
        authorizationService.IsWriter().Returns(false);

        var query = GenerateSearchQueryForUnauthenticated();
        searchApiClient.Search(null, null).ReturnsForAnyArgs(searchResult);

        await searchService.Search(query);
        await entryRepository.Received().GetByIdsForSearchResults(searchResult.EntryIds);
    }

    [TestCase("test", null)]
    [TestCase("test", new[] { 6 })]
    public async Task Recommend_WithPhrase_CallsRepositoryFunctions(string searchPhrase, int[] languageIds = null)
    {
        await searchService.Recommend(searchPhrase, languageIds);
        await searchApiClient.Received().Recommend(searchPhrase, languageIds);
    }

    [TestCase("test", 1)]
    [TestCase("", 0)]
    public async Task Search_WithoutHits_LogsUnsuccessfulSearchOnlyWithPhrase(string phrase, int expectedCalls)
    {
        var query = new SearchQuery
        {
            Phrase = phrase
        };

        searchApiClient.Search(null, null).ReturnsForAnyArgs(emptySearchResult);

        await searchService.Search(query);

        await searchStatisticService.Received(expectedCalls).LogUnsuccessfulSearch(searchFilterParameter, null);
    }

    [Test]
    public async Task Search_WithValidData_DeterminesEntryNotePatterns()
    {
        authorizationService.IsAdmin().Returns(false);
        authorizationService.IsWriter().Returns(false);
        authorizationService.IsSuperUser().Returns(false);
        var query = new SearchQuery { Phrase = "A" };
        searchApiClient.Search(null, null).ReturnsForAnyArgs(searchResult);
        entryRepository.GetByIdsForSearchResults(searchResult.EntryIds).Returns(new List<Entry>
        {
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Translations = new List<EntryLanguage>
                {
                    new()
                    {
                        Note = "X",
                        Language = new Language
                        {
                            CreatedBy = null,
                            ModifiedBy = null,
                            IsoCode = null,
                            SortIndex = 1
                        },
                        Sequence = 1
                    }
                }
            }
        });

        await searchService.Search(query);

        entryNotePatternService.Received(1).DetermineEntryNotePatterns("X");
    }

    [Test]
    public async Task Search_AsNonAdmin_ResetsExcludeFilters()
    {
        authorizationService.IsAdmin().Returns(false);
        var query = new SearchQuery
        {
            AdminInfosExclude = true,
            CollectionsExclude = true,
            CreatedByExclude = true,
            GlossariesExclude = true,
            ModifiedByExclude = true,
            ModifiedPeriodExclude = true
        };

        await searchService.Search(query);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(query.AdminInfosExclude, Is.False);
            Assert.That(query.CollectionsExclude, Is.False);
            Assert.That(query.CreatedByExclude, Is.False);
            Assert.That(query.GlossariesExclude, Is.False);
            Assert.That(query.ModifiedByExclude, Is.False);
            Assert.That(query.ModifiedPeriodExclude, Is.False);
        }
    }
    private static SearchQuery GenerateSearchQueryForUnauthenticated()
    {
        return new SearchQuery
        {
            Phrase = "",
            PageIndex = 1,
            PageSize = 1,
            SourceLanguageIds = [2, 3],
            TargetLanguageIds = [3, 4, 5, 6, 7, 8],
            Offices = [1],
            LenochClassifications = [100],
            Collections = [10329],
            Status = [Status.Validated],
            Fields = new SearchQueryFields
            {
                Term = true,
                Name = true,
                Abbreviation = true,
                Phraseology = true,
                Definition = true,
                Note = true,
                Context = true,
                Source = true,
                Country = true,
            }
        };
    }

    private static SearchQuery GenerateSearchQuery()
    {
        return new SearchQuery
        {
            Phrase = "",
            PageIndex = 1,
            PageSize = 1,
            SourceLanguageIds = [2, 3],
            TargetLanguageIds = [3, 4, 5, 6, 7, 8],
            Offices = [1],
            LenochClassifications = [100],
            Collections = [10329],
            Status = [Status.Validated],
            AdminInfos = [2],
            CommentStatus = [CommentStatus.Empty],
            CreatedBy = "test@test.ch",
            ModifiedBy = "test@test.ch",
            ModifiedTo = DateTime.Today,
            ModifiedFrom = DateTime.Today,
            Fields = new SearchQueryFields
            {
                Term = true,
                Name = true,
                Abbreviation = true,
                Phraseology = true,
                Definition = true,
                Source = true,
                Country = true,
                Comment = true,
                Metadata = true
            }
        };
    }

    private static string GetSeparatedEntryNumbers()
    {
        return string.Join(',', Enumerable.Range(1, 300));
    }
}
