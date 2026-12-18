using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bk.Termdat.Business.Domain.Projections;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.CrossCutting.Configuration;
using Bk.Termdat.Infrastructure.Search.Repositories;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Util;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NUnit.Framework;
using CommentStatus = Bk.Termdat.Business.Resource.Models.CommentStatus;

namespace Bk.Termdat.Infrastructure.Search.Tests.Repositories;

[TestFixture]
internal class SearchRepositoryTests
{
    private const string RankingPhrase = "Aufsicht";

    private SearchRepository searchRepository;
    private SearchGateway gateway;
    private SearchRepository sharedGeneratedRepository;
    private SearchGateway sharedGeneratedGateway;
    private SearchRepository sharedCombinedRepository;
    private SearchGateway sharedCombinedGateway;
    private SearchFilterParameter searchFilterParameter;
    private SearchFields searchFields;
    private IOptions<SearchOptions> searchOptions;
    private IList<IndexEntry> indexEntries;
    private readonly SearchOptions defaultSearchOptions = new()
    {
        RefreshDelay = 5.0f,
        PreferredEntrySequenceId = "1",
        AchOfficeId = 1,
        QueryBoostHighestPriority = 10.0f,
        QueryBoostVeryHighPriority = 7.5f,
        QueryBoostMidPriority = 4.0f,
        QueryBoostLowPriority = 3.0f,
        QueryBoostVeryLowPriority = 2.0f,
        QueryBoostLowestPriority = 1.5f,
        RecommendationMinLength = 4,
        RecommendationResultSize = 10,
        RecreateIndexOnStartUp = true
    };

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        searchOptions = Substitute.For<IOptions<SearchOptions>>();
        searchOptions.Value.Returns(defaultSearchOptions);

        indexEntries = TestHelpers.GenerateIndexEntries();

        sharedGeneratedGateway = new TestSearchGateway(Substitute.For<ILogger<SearchGateway>>(), searchOptions, null);
        sharedGeneratedRepository = new SearchRepository(Substitute.For<ILogger<SearchRepository>>(), sharedGeneratedGateway, searchOptions);
        await sharedGeneratedRepository.ImportEntries(indexEntries.ToAsyncEnumerable(), CancellationToken.None);

        var combinedEntries = TestHelpers.GetStaticIndexEntries();
        combinedEntries.AddRange(indexEntries);
        sharedCombinedGateway = new TestSearchGateway(Substitute.For<ILogger<SearchGateway>>(), searchOptions, null);
        sharedCombinedRepository = new SearchRepository(Substitute.For<ILogger<SearchRepository>>(), sharedCombinedGateway, searchOptions);
        await sharedCombinedRepository.ImportEntries(combinedEntries.ToAsyncEnumerable(), CancellationToken.None);
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        sharedGeneratedGateway.Dispose();
        sharedCombinedGateway.Dispose();
    }

    [SetUp]
    public void Setup()
    {
        gateway = new TestSearchGateway(Substitute.For<ILogger<SearchGateway>>(), searchOptions, null);
        searchRepository = new SearchRepository(Substitute.For<ILogger<SearchRepository>>(), gateway, searchOptions);
    }

    [TearDown]
    public void TearDown()
    {
        gateway.Dispose();
    }

    [Test]
    public async Task ImportEntries_WithValidEntries_AddsEntryToIndex()
    {
        var localEntries = TestHelpers.GenerateIndexEntries(40, 10);
        await searchRepository.ImportEntries(localEntries.ToAsyncEnumerable(), CancellationToken.None);

        var query = new MatchAllDocsQuery();
        ExecuteWithSearcher(searcher =>
        {
            var docs = searcher.Search(query, 100000);

            Assert.That(docs?.TotalHits, Is.EqualTo(40));

            var entry1 = GetIndexEntry(searcher.Doc(docs.ScoreDocs[0].Doc));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(entry1.EntryId, Is.EqualTo(localEntries[0].EntryId));
                Assert.That(entry1.LanguageId, Is.EqualTo(localEntries[0].LanguageId));
                Assert.That(entry1.SequenceId, Is.EqualTo(localEntries[0].SequenceId));

                Assert.That(entry1.Terminus, Is.EqualTo(localEntries[0].Terminus));
                Assert.That(entry1.Abbreviation, Is.EqualTo(localEntries[0].Abbreviation));
                Assert.That(entry1.Name, Is.EqualTo(localEntries[0].Name));
                Assert.That(entry1.Phraseology, Is.EqualTo(localEntries[0].Phraseology));
                Assert.That(entry1.Definition, Is.EqualTo(localEntries[0].Definition));
                Assert.That(entry1.Note, Is.EqualTo(localEntries[0].Note));
                Assert.That(entry1.Context, Is.EqualTo(localEntries[0].Context));
                Assert.That(entry1.Metadata, Is.EqualTo(localEntries[0].Metadata));
                Assert.That(entry1.Country, Is.EqualTo(localEntries[0].Country));
            }
        });
    }

    [Test]
    public async Task ImportEntries_WithNullValues_AddsEntryToIndex()
    {
        var localEntries = TestHelpers.GenerateIndexEntries(40, 10);
        var indexEntry = localEntries.First();
        indexEntry.CreatedBy = null;
        indexEntry.ModifiedBy = null;
        indexEntry.Comment = null;
        indexEntry.Terminus = null;
        indexEntry.Abbreviation = null;
        indexEntry.Name = null;
        indexEntry.Phraseology = null;
        indexEntry.Definition = null;
        indexEntry.Note = null;
        indexEntry.Context = null;
        indexEntry.Metadata = null;
        indexEntry.Country = null;

        await searchRepository.ImportEntries(localEntries.ToAsyncEnumerable(), CancellationToken.None);

        var query = new MatchAllDocsQuery();
        ExecuteWithSearcher(searcher =>
        {
            var docs = searcher.Search(query, 100000);

            Assert.That(docs?.TotalHits, Is.EqualTo(40));

            var entry1 = GetIndexEntry(searcher.Doc(docs.ScoreDocs[0].Doc));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(entry1.EntryId, Is.EqualTo(indexEntry.EntryId));
                Assert.That(entry1.LanguageId, Is.EqualTo(indexEntry.LanguageId));
                Assert.That(entry1.SequenceId, Is.EqualTo(indexEntry.SequenceId));
                Assert.That(entry1.Abbreviation, Is.Null);
                Assert.That(entry1.Name, Is.Null);
                Assert.That(entry1.Terminus, Is.Null);
                Assert.That(entry1.Phraseology, Is.Null);
                Assert.That(entry1.Context, Is.Null);
                Assert.That(entry1.Country, Is.Null);
                Assert.That(entry1.Definition, Is.Null);
                Assert.That(entry1.Note, Is.Null);
                Assert.That(entry1.Metadata, Is.Null);
            }
        });
    }

    [Test]
    public async Task ImportEntries_WithInvalidEntries_SkipsFaultyEntriesWithoutThrowing()
    {
        var indexEntriesLocal = new[] { indexEntries[0], null, indexEntries[1], default, indexEntries[2], new IndexEntry(), indexEntries[3] }.ToAsyncEnumerable();
        await searchRepository.ImportEntries(indexEntriesLocal, CancellationToken.None);

        var query = new MatchAllDocsQuery();
        ExecuteWithSearcher(searcher =>
        {
            var docs = searcher.Search(query, 100000);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(docs, Is.Not.Null);
                Assert.That(docs.TotalHits, Is.EqualTo(5));
            }
        });
    }

    [Test]
    public async Task ImportEntries_WithMultipleEntries_AddsAllEntriesToIndex()
    {
        var localEntries = TestHelpers.GenerateIndexEntries(40, 10);
        await searchRepository.ImportEntries(localEntries.ToAsyncEnumerable(), CancellationToken.None);

        var query = new MatchAllDocsQuery();
        ExecuteWithSearcher(searcher =>
        {
            var docs = searcher.Search(query, 100000);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(docs, Is.Not.Null);
                Assert.That(docs.TotalHits, Is.EqualTo(40));
            }
        });
    }

    [Test]
    public void AddEntries_WithMultipleEntries_AddsEntriesToIndex()
    {
        var localEntries = TestHelpers.GenerateIndexEntries(40, 10);
        searchRepository.AddEntries(localEntries);

        var query = new MatchAllDocsQuery();
        ExecuteWithSearcher(searcher =>
        {
            var docs = searcher.Search(query, 100000);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(docs, Is.Not.Null);
                Assert.That(docs.TotalHits, Is.EqualTo(40));
            }
        });
    }

    [Test]
    public void Search_WithMatchingPhrase_ReturnsEntries()
    {
        var searchPhrase = "XSS";

        GenerateFilterParameterAndFields(searchPhrase);

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
        }

        foreach (var hit in result.EntryIds)
        {
            var id = hit;
            var dataEntries = indexEntries.Where(d => d.EntryId == id).ToList();
            var hasMatchingEntry = dataEntries.Any(e =>
                e.Terminus.Contains(searchPhrase) ||
                e.Name.Contains(searchPhrase) ||
                e.Abbreviation.Contains(searchPhrase) ||
                e.Phraseology.Contains(searchPhrase));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dataEntries, Is.Not.Empty);
                Assert.That(hasMatchingEntry, Is.True);
            }
        }
    }

    [Test]
    public void Search_WithLimit_ReturnsLimitedEntries()
    {
        GenerateFilterParameterAndFields("XSS");
        searchFilterParameter.PageSize = 10;

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.EqualTo(10));
        }
    }

    [Test]
    public void Search_WithLanguageFilter_ReturnsFilteredEntries()
    {
        var searchPhrase = "JSON";
        GenerateFilterParameterAndFields(searchPhrase);
        searchFilterParameter.SourceLanguageIds = [7];
        searchFilterParameter.PageSize = 4000;

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
        }

        foreach (var hit in result.EntryIds)
        {
            var id = hit;
            var dataEntries = indexEntries.Where(d => d.EntryId == id && d.LanguageId == 7).ToList();
            var hasMatchingEntry = dataEntries.Any(e =>
                e.Terminus.Contains(searchPhrase) ||
                e.Name.Contains(searchPhrase) ||
                e.Abbreviation.Contains(searchPhrase) ||
                e.Phraseology.Contains(searchPhrase));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dataEntries, Is.Not.Empty);
                Assert.That(hasMatchingEntry, Is.True);
            }
        }
    }

    [Test]
    public void Search_WithMultipleLanguageFilters_ReturnsFilteredEntriesInAnyOfTheLanguagesProvided()
    {
        var searchPhrase = "JSON";
        GenerateFilterParameterAndFields(searchPhrase);
        var multipleSourceLanguageIds = new[] { 7, 6 };
        var singleSourceLanguageId = new[] { 7 };
        searchFilterParameter.PageSize = 4000;

        searchFilterParameter.SourceLanguageIds = multipleSourceLanguageIds;
        var resultMultiple = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        searchFilterParameter.SourceLanguageIds = singleSourceLanguageId;
        var resultSingle = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultMultiple, Is.Not.Null);
            Assert.That(resultMultiple.EntryIds, Is.Not.Empty);
            Assert.That(resultMultiple.TotalEntryCount, Is.GreaterThan(0));
            Assert.That(resultSingle.EntryIds, Is.Not.Empty);
            Assert.That(resultSingle.TotalEntryCount, Is.GreaterThan(0));
            Assert.That(resultMultiple.TotalEntryCount, Is.GreaterThan(resultSingle.TotalEntryCount));
        }

        foreach (var hit in resultMultiple.EntryIds)
        {
            var id = hit;
            var dataEntries = indexEntries.Where(d => d.EntryId == id && multipleSourceLanguageIds.Contains(d.LanguageId)).ToList();
            var hasMatchingEntry = dataEntries.Any(e =>
                e.Terminus.Contains(searchPhrase) ||
                e.Name.Contains(searchPhrase) ||
                e.Abbreviation.Contains(searchPhrase) ||
                e.Phraseology.Contains(searchPhrase));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dataEntries, Is.Not.Empty);
                Assert.That(hasMatchingEntry, Is.True);
            }
        }
    }

    [TestCase(0, null)]
    [TestCase(0, new[] { 7 })]
    public void Recommend_WithTerminusPhrase_ReturnsMatchingEntries(int entryIndex, int[] languageIds)
    {
        var phrase = indexEntries[entryIndex].Terminus;
        var result = sharedGeneratedRepository.Recommend(phrase, languageIds).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Count, Is.GreaterThanOrEqualTo(1));
        }
    }

    [TestCase(0, null)]
    [TestCase(0, new[] { 6 })]
    public void Recommend_WithNamePhrase_ReturnsMatchingEntries(int entryIndex, int[] languageIds)
    {
        var phrase = indexEntries[entryIndex].Name;

        var result = sharedGeneratedRepository.Recommend(phrase, languageIds).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Count, Is.GreaterThanOrEqualTo(1));
        }
    }

    [TestCase(0, null)]
    [TestCase(0, new[] { 7 })]
    public void Recommend_WithPhraseologyPhrase_ReturnsMatchingEntries(int entryIndex, int[] languageIds)
    {
        var phrase = indexEntries[entryIndex].Phraseology;
        var result = sharedGeneratedRepository.Recommend(phrase, languageIds).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Count, Is.GreaterThanOrEqualTo(1));
        }
    }

    [Test]
    public async Task Recommend_WithWildcardMatches_SortsHitsByLengthThenByScore()
    {
        var data = TestHelpers.GetStaticIndexEntries();
        data.Add(new IndexEntry
        {
            EntryId = 11,
            SequenceId = 1,
            LanguageId = 8,
            OfficeId = 3,
            CollectionId = 68,
            CollectionIsActive = true,
            RelatedCollections = [200],
            LenochClassifications = [200],
            Glossaries = [300],
            Status = Business.Domain.Models.Status.Validated,
            Reliability = Business.Domain.Models.Reliability.Approved,
            Terminus = "Unique Office3"
        });
        data.AddRange(CreateBalancedReliabilityBackgroundEntries());
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        var results = searchRepository.Recommend("UNIQUE").ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(results, Is.Not.Empty);
            Assert.That(results.Count, Is.EqualTo(10));

            Assert.That(results[0], Is.EqualTo("UNIQUE"));
            Assert.That(results[1], Is.EqualTo("UNIQUE Name"));
            Assert.That(results[2], Is.EqualTo("UNIQUEPARTIAL"));
            Assert.That(results[3], Is.EqualTo("Unique Office3"));
            Assert.That(results[4], Is.EqualTo("uNiQuE Office1"));
            Assert.That(results[5], Is.EqualTo("UNIQUE Terminus"));
            Assert.That(results[6], Is.EqualTo("UNIQUE Approved"));
            Assert.That(results[7], Is.EqualTo("UNIQUE Verified"));
            Assert.That(results[8], Is.EqualTo("UNIQUE Tentative"));
            Assert.That(results[9], Is.EqualTo("UNIQUE Validated"));
        }
    }

    [Test]
    public async Task Recommend_WithActiveCollectionEntriesOnly_ShouldReturnFilteredResult()
    {
        var data = new List<IndexEntry>
        {
            new()
            {
                EntryId = 42,
                CollectionIsActive = true,
                Terminus = "Dummy Town"
            },
            new()
            {
                EntryId = 666,
                CollectionIsActive = false,
                Terminus = "Dummy Street"
            }
        };
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        var results = searchRepository.Recommend("Dummy", includeDeactivatedCollectionEntries: false).ToList();
        Assert.That(results, Is.Not.Empty);
        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results.Single(), Is.EqualTo("Dummy Town"));
    }

    [Test]
    public async Task Recommend_IncludeDeactivatedCollectionEntries_ShouldReturnResult()
    {
        var data = new List<IndexEntry>
        {
            new()
            {
                EntryId = 42,
                CollectionIsActive = true,
                Terminus = "Dummy Town"
            },
            new()
            {
                EntryId = 666,
                CollectionIsActive = false,
                Terminus = "Dummy Street"
            }
        };
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        var results = searchRepository.Recommend("Dummy", includeDeactivatedCollectionEntries: true).ToList();
        Assert.That(results, Is.Not.Empty);
        Assert.That(results.Count, Is.EqualTo(2));
        Assert.That(results.First(), Is.EqualTo("Dummy Town"));
        Assert.That(results.Last(), Is.EqualTo("Dummy Street"));
    }

    [Test]
    public void Recommend_WithMultipleTerms_UsesTermsInConjunction()
    {
        var results = sharedCombinedRepository.Recommend("Unique offi").ToList();
        var results2 = sharedCombinedRepository.Recommend("UNIQUE te").ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(results[0], Is.EqualTo("uNiQuE Office1"));
            Assert.That(results[1], Is.EqualTo("uNiQuE Office3"));

            Assert.That(results2.Count, Is.EqualTo(2));
            Assert.That(results2[0], Is.EqualTo("UNIQUE Terminus"));
            Assert.That(results2[1], Is.EqualTo("UNIQUE Tentative"));
        }
    }

    [Test]
    public void Recommend_WithDuplicateTerms_DoesNotReturnDuplicates()
    {
        var results = sharedCombinedRepository.Recommend("SUPERUNIQUE", [10]).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(results, Is.Not.Empty);
            Assert.That(results.Count, Is.EqualTo(1));

            Assert.That(results[0], Is.EqualTo("SUPERUNIQUE"));
        }
    }

    [Test]
    public void Recommend_WithNullOrTooShortPhrase_ReturnsEmptyResult()
    {
        var resultsNull = sharedGeneratedRepository.Recommend(null).ToList();
        var resultsBelowMin = sharedGeneratedRepository.Recommend("Com").ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultsNull, Is.Empty);
            Assert.That(resultsBelowMin, Is.Empty);
        }
    }

    [Test]
    public async Task Recommend_WithDeletedFlagFilter_ReturnsEntriesCorrectly()
    {
        const string searchPhrase = "UNIQUE";
        var data = TestHelpers.GenerateIndexEntries(40, 40).ToArray();

        data[0].Name = searchPhrase;
        data[0].Deleted = true;

        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        var resultWithoutDeleted = searchRepository.Recommend(searchPhrase).ToList();
        var resultIncludingDeleted = searchRepository.Recommend(searchPhrase, null, true).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultWithoutDeleted, Is.Empty);
            Assert.That(resultIncludingDeleted, Is.Not.Empty);
            Assert.That(resultIncludingDeleted.Count, Is.EqualTo(1));
        }
    }

    [Test]
    public void Recommend_WithMixedStatuses_PrioritizesValidatedEntries()
    {
        var results = sharedCombinedRepository.Recommend("UNIQUE", [8]).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(results, Is.Not.Empty);
            Assert.That(results.Count, Is.EqualTo(2));

            Assert.That(results[0], Is.EqualTo("UNIQUE Validated"));
            Assert.That(results[1], Is.EqualTo("UNIQUE InProgress"));
        }
    }

    [Test]
    public void Recommend_WithMixedOffices_PrioritizesAchOfficeEntries()
    {
        var results = sharedCombinedRepository.Recommend("UNIQUE", [7]).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(results, Is.Not.Empty);
            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(results[0], Is.EqualTo("uNiQuE Office1"));
            Assert.That(results[1], Is.EqualTo("uNiQuE Office3"));
        }
    }

    [Test]
    public void Recommend_WithPreferredSequenceIds_PrioritizesPreferredEntries()
    {
        var results = sharedCombinedRepository.Recommend("PREFERRED").ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(results, Is.Not.Empty);
            Assert.That(results.Count, Is.EqualTo(3));
            Assert.That(results[0], Is.EqualTo("PREFERRED 1"));
            Assert.That(results[1], Is.EqualTo("preferred 2"));
            Assert.That(results[2], Is.EqualTo("PrEfErReD 3"));
        }
    }

    [Test]
    public async Task Recommend_WithVaryingReliabilities_PrioritizesByReliability()
    {
        var data = TestHelpers.GetStaticIndexEntries();

        foreach (var indexEntry in data)
        {
            indexEntry.Terminus = $"UNIQUE {(int)indexEntry.Reliability}";
        }

        data.AddRange(CreateBalancedReliabilityBackgroundEntries());
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        var results = searchRepository.Recommend("UNIQUE", [6]).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(results, Is.Not.Empty);
            Assert.That(results.Count, Is.EqualTo(5));
            Assert.That(results[0], Is.EqualTo("UNIQUE 4"));
            Assert.That(results[1], Is.EqualTo("UNIQUE 3"));
            Assert.That(results[2], Is.EqualTo("UNIQUE 2"));
            Assert.That(results[3], Is.EqualTo("UNIQUE 1"));
            Assert.That(results[4], Is.EqualTo("UNIQUE 0"));
        }
    }

    [Test]
    public async Task Search_WithDeletedFlagFilter_ReturnsEntriesCorrectly()
    {
        const string searchPhrase = "UNIQUE";
        var data = TestHelpers.GenerateIndexEntries(40, 40).ToArray();

        data[0].Abbreviation = searchPhrase;
        data[1].Abbreviation = searchPhrase;
        data[2].Abbreviation = searchPhrase;
        data[2].Deleted = true;
        data[3].Abbreviation = searchPhrase;
        data[3].Deleted = true;

        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        GenerateFilterParameterAndFields(searchPhrase);

        var resultWithoutDeleted = searchRepository.Search(searchFilterParameter, searchFields);
        var resultIncludingDeleted = searchRepository.Search(searchFilterParameter, searchFields, true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultWithoutDeleted, Is.Not.Null);
            Assert.That(resultWithoutDeleted.TotalEntryCount, Is.EqualTo(2));
            Assert.That(resultWithoutDeleted.EntryIds.Count(), Is.EqualTo(2));
            Assert.That(resultIncludingDeleted, Is.Not.Null);
            Assert.That(resultIncludingDeleted.TotalEntryCount, Is.EqualTo(4));
            Assert.That(resultIncludingDeleted.EntryIds.Count(), Is.EqualTo(4));
        }
    }

    [Test]
    public async Task Search_WithDeletedSearchButWithoutPriority_ReturnsEntriesCorrectly()
    {
        var data = TestHelpers.GenerateIndexEntries(40, 40).ToArray();

        data[1].Deleted = true;
        data[2].Deleted = true;
        data[3].Deleted = true;

        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        GenerateFilterParameterAndFields("");

        searchFilterParameter.Deleted = true;
        searchFilterParameter.DeletedPriority = false;

        var resultIncludingDeleted = searchRepository.Search(searchFilterParameter, searchFields, true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultIncludingDeleted, Is.Not.Null);
            Assert.That(resultIncludingDeleted.TotalEntryCount, Is.EqualTo(3));
            Assert.That(resultIncludingDeleted.EntryIds.Count(), Is.EqualTo(3));
        }
    }

    [Test]
    public async Task Search_WithDeletedAndPrioritySearch_ReturnsEntriesCorrectly()
    {
        var data = TestHelpers.GenerateIndexEntries(40, 40).ToArray();

        data[1].Deleted = true;
        data[2].Deleted = true;
        data[3].Deleted = true;

        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        GenerateFilterParameterAndFields("");

        searchFilterParameter.Deleted = true;
        searchFilterParameter.DeletedPriority = true;

        var resultIncludingDeleted = searchRepository.Search(searchFilterParameter, searchFields);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultIncludingDeleted, Is.Not.Null);
            Assert.That(resultIncludingDeleted.TotalEntryCount, Is.EqualTo(37));
            Assert.That(resultIncludingDeleted.EntryIds.Count(), Is.EqualTo(37));
        }
    }

    [Test]
    public async Task Search_WithCommentStatus_ReturnsEntriesCorrectly()
    {
        var data = TestHelpers.GenerateIndexEntries(100).ToList();

        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        searchFilterParameter = new SearchFilterParameter
        {
            Phrase = string.Empty,
            PageIndex = 1,
            PageSize = 1000,
            CommentStatus = [CommentStatus.Filled]
        };

        searchFields = new SearchFields
        {
            Name = true,
            Phraseology = true,
            Abbreviation = true,
        };

        var resultsTrue = searchRepository.Search(searchFilterParameter, searchFields);

        searchFilterParameter = new SearchFilterParameter
        {
            Phrase = string.Empty,
            PageIndex = 1,
            PageSize = 1000,
            CommentStatus = [CommentStatus.Empty]
        };

        searchFields = new SearchFields
        {
            Name = true,
            Phraseology = true,
            Abbreviation = true,
        };

        var resultsFalse = searchRepository.Search(searchFilterParameter, searchFields);

        searchFilterParameter = new SearchFilterParameter
        {
            Phrase = string.Empty,
            PageIndex = 1,
            PageSize = 1000,
            CommentStatus = [CommentStatus.Filled, CommentStatus.Empty]
        };

        searchFields = new SearchFields
        {
            Name = true,
            Phraseology = true,
            Abbreviation = true,
        };

        var resultsTrueAndFalse = searchRepository.Search(searchFilterParameter, searchFields);

        var expectedTrue = data.Count(d => !string.IsNullOrWhiteSpace(d.Comment));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultsTrue, Is.Not.Null);
            Assert.That(resultsTrue.TotalEntryCount, Is.EqualTo(expectedTrue));
            Assert.That(resultsTrue.EntryIds.Count(), Is.EqualTo(expectedTrue));
        }

        var expectedFalse = data.Count(d => string.IsNullOrWhiteSpace(d.Comment));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultsFalse, Is.Not.Null);
            Assert.That(resultsFalse.TotalEntryCount, Is.EqualTo(expectedFalse));
            Assert.That(resultsFalse.EntryIds.Count(), Is.EqualTo(expectedFalse));
        }

        var expectedTrueAndFalse = data.Count;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultsTrueAndFalse, Is.Not.Null);
            Assert.That(resultsTrueAndFalse.TotalEntryCount, Is.EqualTo(expectedTrueAndFalse));
            Assert.That(resultsTrueAndFalse.EntryIds.Count(), Is.EqualTo(expectedTrueAndFalse));
        }
    }

    [Test]
    public async Task Search_ForFieldComment_ReturnsEntriesCorrectly()
    {
        var data = TestHelpers.GetStaticIndexEntries().ToArray();

        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        searchFilterParameter = new SearchFilterParameter
        {
            Phrase = "excellent contribution",
            PageIndex = 1,
            PageSize = 1000
        };

        searchFields = new SearchFields
        {
            Name = true,
            Phraseology = true,
            Abbreviation = true,
        };

        var resultsWithoutCommentField = searchRepository.Search(searchFilterParameter, searchFields);

        searchFilterParameter = new SearchFilterParameter
        {
            Phrase = "excellent contribution",
            PageIndex = 1,
            PageSize = 1000
        };

        searchFields = new SearchFields
        {
            Name = true,
            Phraseology = true,
            Abbreviation = true,
            Comment = true
        };

        var resultsWithCommentField = searchRepository.Search(searchFilterParameter, searchFields);

        searchFilterParameter = new SearchFilterParameter
        {
            Phrase = "excellent contribution",
            PageIndex = 1,
            PageSize = 1000,
            CommentStatus = [CommentStatus.Empty]
        };

        searchFields = new SearchFields
        {
            Name = true,
            Phraseology = true,
            Abbreviation = true,
            Comment = true
        };

        var resultsForImpossibleSearch = searchRepository.Search(searchFilterParameter, searchFields);

        var expectedWithoutComment = 0;
        Assert.That(resultsWithoutCommentField, Is.Not.Null);
        Assert.That(resultsWithoutCommentField.TotalEntryCount, Is.EqualTo(expectedWithoutComment));
        Assert.That(resultsWithoutCommentField.EntryIds.Count(), Is.EqualTo(expectedWithoutComment));

        var expectedWithComment = 1;
        Assert.That(resultsWithCommentField, Is.Not.Null);
        Assert.That(resultsWithCommentField.TotalEntryCount, Is.EqualTo(expectedWithComment));
        Assert.That(resultsWithCommentField.EntryIds.Count(), Is.EqualTo(expectedWithComment));

        var expectedImpossibleSearch = 0;
        Assert.That(resultsForImpossibleSearch, Is.Not.Null);
        Assert.That(resultsForImpossibleSearch.TotalEntryCount, Is.EqualTo(expectedImpossibleSearch));
        Assert.That(resultsForImpossibleSearch.EntryIds.Count(), Is.EqualTo(expectedImpossibleSearch));
    }

    [Test]
    public async Task DeleteEntries_WithExistingEntryIds_RemovesMatchingEntries()
    {
        var localEntries = TestHelpers.GenerateIndexEntries(40, 10);
        await searchRepository.ImportEntries(localEntries.ToAsyncEnumerable(), CancellationToken.None);

        var matchId1Query = new TermQuery(new Term(nameof(IndexEntry.EntryId), localEntries[0].EntryId.ToString()));
        var matchId2Query = new TermQuery(new Term(nameof(IndexEntry.EntryId), localEntries[1].EntryId.ToString()));
        var matchId3Query = new TermQuery(new Term(nameof(IndexEntry.EntryId), localEntries[2].EntryId.ToString()));
        var totalQuery = new MatchAllDocsQuery();

        ExecuteWithSearcher(searcher =>
        {
            var matchId1Docs = searcher.Search(matchId1Query, 100000);
            var matchId2Docs = searcher.Search(matchId2Query, 100000);
            var matchId3Docs = searcher.Search(matchId3Query, 100000);
            var total = searcher.Search(totalQuery, 100000);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(matchId1Docs.TotalHits, Is.EqualTo(4));
                Assert.That(matchId2Docs.TotalHits, Is.EqualTo(4));
                Assert.That(matchId3Docs.TotalHits, Is.EqualTo(4));
                Assert.That(total.TotalHits, Is.EqualTo(40));
            }
        });

        searchRepository.DeleteEntries([localEntries[0].EntryId, localEntries[2].EntryId]);
        ExecuteWithSearcher(searcher =>
        {
            var matchId1AfterDeleteDocs = searcher.Search(matchId1Query, 100000);
            var matchId2AfterDeleteDocs = searcher.Search(matchId2Query, 100000);
            var matchId3AfterDeleteDocs = searcher.Search(matchId3Query, 100000);
            var totalAfterDelete = searcher.Search(new MatchAllDocsQuery(), 100000);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(matchId1AfterDeleteDocs.TotalHits, Is.EqualTo(0));
                Assert.That(matchId2AfterDeleteDocs.TotalHits, Is.EqualTo(4));
                Assert.That(matchId3AfterDeleteDocs.TotalHits, Is.EqualTo(0));
                Assert.That(totalAfterDelete.TotalHits, Is.EqualTo(32));
            }
        });
    }

    [Test]
    public async Task UpdateEntries_WithModifiedEntry_UpdatesIndexedEntry()
    {
        var localEntries = TestHelpers.GenerateIndexEntries(10, 10);
        localEntries[0].LanguageId = 1;
        localEntries[1].EntryId = localEntries[0].EntryId;
        localEntries[1].LanguageId = 2;
        localEntries[2].EntryId = localEntries[0].EntryId;
        localEntries[2].LanguageId = 3;
        await searchRepository.ImportEntries(new[] { localEntries[0], localEntries[1], localEntries[2], localEntries[3], localEntries[4], localEntries[5] }.ToAsyncEnumerable(), CancellationToken.None);

        var matchQuery = new TermQuery(new Term(nameof(IndexEntry.EntryId), localEntries[0].EntryId.ToString()));
        IndexEntry oldEntry1 = null;
        ExecuteWithSearcher(searcher =>
        {
            var docs = searcher.Search(matchQuery, 100000);

            Assert.That(docs.TotalHits, Is.EqualTo(3));
            oldEntry1 = GetIndexEntry(searcher.Doc(docs.ScoreDocs[0].Doc));
        });

        localEntries[0].Name = "NEW Name";
        localEntries[0].Terminus = "NEW Terminus";
        localEntries[0].Phraseology = "NEW Phraseology";
        localEntries[0].Abbreviation = "NEW Abbreviation";

        searchRepository.UpdateEntries([localEntries[0], localEntries[1], localEntries[2]]);
        ExecuteWithSearcher(searcher =>
        {
            var afterUpdateDocs = searcher.Search(matchQuery, 100000);
            Assert.That(afterUpdateDocs.TotalHits, Is.EqualTo(3));

            var entries = afterUpdateDocs.ScoreDocs.Select(d => GetIndexEntry(searcher.Doc(d.Doc))).ToList();

            var entry1 = entries.Single(e => e.EntryId == localEntries[0].EntryId && e.LanguageId == localEntries[0].LanguageId && e.SequenceId == localEntries[0].SequenceId);
            var entry2 = entries.Single(e => e.EntryId == localEntries[1].EntryId && e.LanguageId == localEntries[1].LanguageId && e.SequenceId == localEntries[1].SequenceId);
            var entry3 = entries.Single(e => e.EntryId == localEntries[2].EntryId && e.LanguageId == localEntries[2].LanguageId && e.SequenceId == localEntries[2].SequenceId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(entry1.Name, Is.Not.EqualTo(oldEntry1.Name));
                Assert.That(entry1.Terminus, Is.Not.EqualTo(oldEntry1.Terminus));
                Assert.That(entry1.Phraseology, Is.Not.EqualTo(oldEntry1.Phraseology));
                Assert.That(entry1.Abbreviation, Is.Not.EqualTo(oldEntry1.Abbreviation));

                AssertIndexEntry(entry1, localEntries[0]);
                AssertIndexEntry(entry2, localEntries[1]);
                AssertIndexEntry(entry3, localEntries[2]);
            }
        });
    }

    [Test]
    public async Task UpdateEntries_WithMultipleEntryIds_UpdatesAllMatchingEntries()
    {
        var localEntries = TestHelpers.GenerateIndexEntries(10, 10);
        localEntries[0].LanguageId = 1;
        localEntries[1].EntryId = localEntries[0].EntryId;
        localEntries[1].LanguageId = 2;
        localEntries[2].EntryId = localEntries[0].EntryId;
        localEntries[2].LanguageId = 3;
        await searchRepository.ImportEntries(new[] { localEntries[0], localEntries[1], localEntries[2], localEntries[3], localEntries[4], localEntries[5] }.ToAsyncEnumerable(), CancellationToken.None);

        var matchQuery = new BooleanQuery
        {
            { new TermQuery(new Term(nameof(IndexEntry.EntryId), localEntries[0].EntryId.ToString())), Occur.SHOULD },
            { new TermQuery(new Term(nameof(IndexEntry.EntryId), localEntries[3].EntryId.ToString())), Occur.SHOULD }
        };
        IndexEntry oldEntry1 = null;
        IndexEntry oldEntry4 = null;
        ExecuteWithSearcher(searcher =>
        {
            var docs = searcher.Search(matchQuery, 100000);

            Assert.That(docs.TotalHits, Is.EqualTo(4));
            oldEntry1 = GetIndexEntry(searcher.Doc(docs.ScoreDocs[0].Doc));
            oldEntry4 = GetIndexEntry(searcher.Doc(docs.ScoreDocs[3].Doc));
        });

        localEntries[0].Name = "NEW Name";
        localEntries[0].Terminus = "NEW Terminus";
        localEntries[0].Phraseology = "NEW Phraseology";
        localEntries[0].Abbreviation = "NEW Abbreviation";
        localEntries[3].Name = "NEW Name";
        localEntries[3].Terminus = "NEW Terminus";
        localEntries[3].Phraseology = "NEW Phraseology";
        localEntries[3].Abbreviation = "NEW Abbreviation";

        searchRepository.UpdateEntries([localEntries[0], localEntries[1], localEntries[2], localEntries[3]]);
        ExecuteWithSearcher(searcher =>
        {
            var afterUpdateDocs = searcher.Search(matchQuery, 100000);
            Assert.That(afterUpdateDocs.TotalHits, Is.EqualTo(4));

            var entries = afterUpdateDocs.ScoreDocs.Select(d => GetIndexEntry(searcher.Doc(d.Doc))).ToList();

            var entry1 = entries.Single(e => e.EntryId == localEntries[0].EntryId && e.LanguageId == localEntries[0].LanguageId && e.SequenceId == localEntries[0].SequenceId);
            var entry2 = entries.Single(e => e.EntryId == localEntries[1].EntryId && e.LanguageId == localEntries[1].LanguageId && e.SequenceId == localEntries[1].SequenceId);
            var entry3 = entries.Single(e => e.EntryId == localEntries[2].EntryId && e.LanguageId == localEntries[2].LanguageId && e.SequenceId == localEntries[2].SequenceId);
            var entry4 = entries.Single(e => e.EntryId == localEntries[3].EntryId && e.LanguageId == localEntries[3].LanguageId && e.SequenceId == localEntries[3].SequenceId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(entry1.Name, Is.Not.EqualTo(oldEntry1.Name));
                Assert.That(entry1.Terminus, Is.Not.EqualTo(oldEntry1.Terminus));
                Assert.That(entry1.Phraseology, Is.Not.EqualTo(oldEntry1.Phraseology));
                Assert.That(entry1.Abbreviation, Is.Not.EqualTo(oldEntry1.Abbreviation));
                Assert.That(entry4.Name, Is.Not.EqualTo(oldEntry4.Name));
                Assert.That(entry4.Terminus, Is.Not.EqualTo(oldEntry4.Terminus));
                Assert.That(entry4.Phraseology, Is.Not.EqualTo(oldEntry4.Phraseology));
                Assert.That(entry4.Abbreviation, Is.Not.EqualTo(oldEntry4.Abbreviation));

                AssertIndexEntry(entry1, localEntries[0]);
                AssertIndexEntry(entry2, localEntries[1]);
                AssertIndexEntry(entry3, localEntries[2]);
            }
        });
    }

    [Test]
    public async Task UpdateEntries_WithRemovedLanguages_DeletesRemovedLanguageDocuments()
    {
        var localEntries = TestHelpers.GenerateIndexEntries(10, 10);
        localEntries[0].LanguageId = 1;
        localEntries[1].EntryId = localEntries[0].EntryId;
        localEntries[1].LanguageId = 2;
        localEntries[2].EntryId = localEntries[0].EntryId;
        localEntries[2].LanguageId = 3;
        await searchRepository.ImportEntries(new[] { localEntries[0], localEntries[1], localEntries[2], localEntries[3] }.ToAsyncEnumerable(), CancellationToken.None);

        var matchQuery = new TermQuery(new Term(nameof(IndexEntry.EntryId), localEntries[0].EntryId.ToString()));
        ExecuteWithSearcher(searcher =>
        {
            var docs = searcher.Search(matchQuery, 100000);
            Assert.That(docs.TotalHits, Is.EqualTo(3));
        });

        searchRepository.UpdateEntries([localEntries[0]]);
        ExecuteWithSearcher(searcher =>
        {
            var afterUpdateDocs = searcher.Search(matchQuery, 100000);
            Assert.That(afterUpdateDocs.TotalHits, Is.EqualTo(1));

            var entries = afterUpdateDocs.ScoreDocs.Select(d => GetIndexEntry(searcher.Doc(d.Doc))).ToList();

            var entry1 = entries.Single(e => e.EntryId == localEntries[0].EntryId && e.LanguageId == localEntries[0].LanguageId && e.SequenceId == localEntries[0].SequenceId);

            AssertIndexEntry(entry1, localEntries[0]);
        });
    }

    [Test]
    public void UpdatesEntriesShouldThrowWithEmpty()
    {
        var indexEntryList = Enumerable.Empty<IndexEntry>();
        Assert.That(() => searchRepository.UpdateEntries(indexEntryList), Throws.InstanceOf<InvalidOperationException>());
    }

    [Test]
    public async Task Search_WithAbbreviationFilter_ReturnsMatchingResult()
    {
        const string phrase = "Abbreviation";
        var data = TestHelpers.GetStaticIndexEntries();
        data.Add(new IndexEntry
        {
            EntryId = 11,
            CollectionIsActive = true,
            Abbreviation = phrase
        });
        data.Add(new IndexEntry
        {
            EntryId = 12,
            CollectionIsActive = true,
            Terminus = phrase
        });
        data.AddRange(TestHelpers.GenerateIndexEntries(40, 10));
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        searchFilterParameter = new SearchFilterParameter
        {
            Phrase = phrase,
            PageIndex = 1,
            PageSize = 1000,
        };

        var fields = new SearchFields
        {
            Terminus = false,
            Name = false,
            Abbreviation = true,
            Phraseology = false,
            Metadata = false
        };
        var result = searchRepository.Search(searchFilterParameter, fields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.TotalEntryCount, Is.EqualTo(1));
            Assert.That(result.EntryIds.First(), Is.EqualTo(11));
        }
    }

    [Test]
    public async Task Search_WithActiveCollectionEntriesOnly_ShouldReturnFilteredResult()
    {
        var data = new List<IndexEntry>
        {
            new()
            {
                EntryId = 42,
                CollectionIsActive = true,
                Terminus = "A"
            },
            new()
            {
                EntryId = 666,
                CollectionIsActive = false,
                Terminus = "A"
            }
        };
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);
        searchFilterParameter = new SearchFilterParameter
        {
            Phrase = "A",
            PageIndex = 1,
            PageSize = 1000
        };

        var result = searchRepository.Search(searchFilterParameter, new SearchFields(), includeDeactivatedCollectionEntries: false);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.TotalEntryCount, Is.EqualTo(1));
        Assert.That(result.EntryIds.Single(), Is.EqualTo(42));
    }

    [Test]
    public async Task Search_WithDeactivatedCollectionEntries_ShouldReturnResult()
    {
        var data = new List<IndexEntry>
        {
            new()
            {
                EntryId = 42,
                CollectionIsActive = true,
                Terminus = "A"
            },
            new()
            {
                EntryId = 666,
                CollectionIsActive = false,
                Terminus = "A"
            }
        };
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);
        searchFilterParameter = new SearchFilterParameter
        {
            Phrase = "A",
            PageIndex = 1,
            PageSize = 1000
        };

        var result = searchRepository.Search(searchFilterParameter, new SearchFields(), includeDeactivatedCollectionEntries: true);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.TotalEntryCount, Is.EqualTo(2));
        Assert.That(result.EntryIds.First(), Is.EqualTo(42));
        Assert.That(result.EntryIds.Last(), Is.EqualTo(666));
    }

    [Test]
    public void Search_WithMutationDateRange_FindsHits()
    {
        var searchPhrase = "CSS";
        GenerateFilterParameterAndFields(searchPhrase);
        searchFilterParameter.ModifiedFrom = DateTime.UtcNow.AddDays(-15);
        searchFilterParameter.ModifiedTo = DateTime.UtcNow;

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
            Assert.That(result.EntryIds.Count, Is.LessThan(244));
        }

        foreach (var hit in result.EntryIds)
        {
            var id = hit;
            var dataEntries = indexEntries.Where(d => d.EntryId == id).ToList();
            var hasMatchingEntry = dataEntries.Any(e =>
                e.Terminus.Contains(searchPhrase) ||
                e.Name.Contains(searchPhrase) ||
                e.Abbreviation.Contains(searchPhrase) ||
                e.Phraseology.Contains(searchPhrase));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dataEntries, Is.Not.Empty);
                Assert.That(hasMatchingEntry, Is.True);
            }
        }
    }

    [Test]
    public void Search_WithMutationDateRangeAndPriority_FindsMoreHits()
    {
        var searchPhrase = "CSS";
        GenerateFilterParameterAndFields(searchPhrase);
        searchFilterParameter.ModifiedFrom = DateTime.UtcNow.AddDays(-390);
        searchFilterParameter.ModifiedTo = DateTime.UtcNow.AddDays(-370);

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
        }

        var entryCounter = result.EntryIds.Count();

        foreach (var hit in result.EntryIds)
        {
            var id = hit;
            var dataEntries = indexEntries.Where(d => d.EntryId == id).ToList();
            var hasMatchingEntry = dataEntries.Any(e =>
                e.Terminus.Contains(searchPhrase) ||
                e.Name.Contains(searchPhrase) ||
                e.Abbreviation.Contains(searchPhrase) ||
                e.Phraseology.Contains(searchPhrase));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dataEntries, Is.Not.Empty);
                Assert.That(hasMatchingEntry, Is.True);
            }
        }

        searchFilterParameter.ModifiedPeriodPriority = true;

        result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
            Assert.That(result.EntryIds.Count, Is.GreaterThan(entryCounter));
        }

        var entryId = result.EntryIds.First();
        var dataEntriesModified = indexEntries.Where(d => d.EntryId == entryId).ToList();

        var hasMatchingModifiedEntry = dataEntriesModified.Any(e =>
            e.Modified > DateTime.UtcNow.AddDays(-382) && e.Modified < DateTime.UtcNow.AddDays(-378));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dataEntriesModified, Is.Not.Empty);
            Assert.That(hasMatchingModifiedEntry, Is.True);
        }
    }

    [Test]
    public void Search_WithPastMutationDate_FindsNoHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.ModifiedFrom = DateTime.UtcNow.AddDays(-600);
        searchFilterParameter.ModifiedTo = DateTime.UtcNow.AddDays(-700);

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.EntryIds, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithMutationDateRangeAndExclude_FindsNoHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.ModifiedFrom = DateTime.UtcNow.AddDays(-1000);
        searchFilterParameter.ModifiedTo = DateTime.UtcNow;

        var includedResult = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(includedResult, Is.Not.Null);
            Assert.That(includedResult.EntryIds, Is.Not.Empty);
        }

        searchFilterParameter.ModifiedPeriodExclude = true;
        var excludedResult = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(excludedResult, Is.Not.Null);
            Assert.That(excludedResult.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithExistingDomain_FindsHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.LenochClassifications = [200];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
        }
    }

    [Test]
    public void Search_WithNonExistingDomain_FindsNoHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.LenochClassifications = [400, 500, 600];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithExistingCollection_FindsHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.Collections = [68, 10301, 10299, 10297, 10292];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
        }
    }

    [Test]
    public void Search_WithExistingCollectionAndPriority_FindsMoreHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.Collections = [68];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.AtLeast(1));
        }

        var entries = result.EntryIds.Count();

        searchFilterParameter.CollectionsPriority = true;

        result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.AtLeast(entries + 1));
            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
        }
    }

    [Test]
    public void Search_WithNonExistingCollection_FindsNoHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.Collections = [645, 343, 18890];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithExistingCollectionAndExclude_FindsNoHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.Collections = [68, 10301, 10299, 10297, 10292];

        var includedResult = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(includedResult, Is.Not.Null);
            Assert.That(includedResult.EntryIds, Is.Not.Empty);
        }

        searchFilterParameter.CollectionsExclude = true;
        var excludedResult = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(excludedResult, Is.Not.Null);
            Assert.That(excludedResult.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithExistingRelatedCollections_FindsHits()
    {
        GenerateFilterParameterAndFields(string.Empty);
        searchFilterParameter.RelatedCollections = [200, 300];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
        }
    }

    [Test]
    public void Search_WithNonExistingRelatedCollections_FindsNoHits()
    {
        GenerateFilterParameterAndFields(string.Empty);
        searchFilterParameter.RelatedCollections = [201, 301];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithExistingGlossary_FindsHits()
    {
        GenerateFilterParameterAndFields(string.Empty);
        searchFilterParameter.Glossaries = [500, 600];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
        }
    }

    [Test]
    public void Search_WithNonExistingGlossary_FindsNoHits()
    {
        GenerateFilterParameterAndFields(string.Empty);
        searchFilterParameter.Glossaries = [645, 343, 18890];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithExistingGlossaryAndExclude_FindsNoHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.Glossaries = [500];

        var includedResult = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(includedResult, Is.Not.Null);
            Assert.That(includedResult.EntryIds, Is.Not.Empty);
        }

        searchFilterParameter.GlossariesExclude = true;
        var excludedResult = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(excludedResult, Is.Not.Null);
            Assert.That(excludedResult.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithExistingCreator_FindsHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.CreatedBy = "test@test.ch";

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
        }
    }

    [Test]
    public void Search_WithExistingCreatorAndPriority_FindsMoreHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.CreatedBy = "test@test.ch";

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
        }

        var entries = result.EntryIds.Count();

        searchFilterParameter.CreatedByPriority = true;

        result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.AtLeast(entries + 1));
            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
        }
    }

    [Test]
    public void Search_WithNonExistingCreator_FindsNoHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.CreatedBy = "miro@test.ch";

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Empty);
        }
    }

    [Test]
    public async Task Search_WithExistingCreatorAndExclude_FindsNoHits()
    {
        GenerateFilterParameterAndFields(string.Empty);
        var localEntries = TestHelpers.GenerateIndexEntries(20, 20);
        foreach (var entry in localEntries)
        {
            entry.CreatedBy = "all@test.ch";
        }
        searchFilterParameter.CreatedBy = "all@test.ch";

        await searchRepository.ImportEntries(localEntries.ToAsyncEnumerable(), CancellationToken.None);

        var includedResult = searchRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(includedResult, Is.Not.Null);
            Assert.That(includedResult.EntryIds, Is.Not.Empty);
        }

        searchFilterParameter.CreatedByExclude = true;
        var excludedResult = searchRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(excludedResult, Is.Not.Null);
            Assert.That(excludedResult.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithExistingModifier_FindsHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.ModifiedBy = "michael@test.ch";

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
        }
    }

    [Test]
    public void Search_WithExistingModifierAndPriority_FindsMoreHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.ModifiedBy = "michael@test.ch";

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
        }

        var entries = result.EntryIds.Count();

        searchFilterParameter.ModifiedByPriority = true;

        result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.AtLeast(entries + 1));
            Assert.That(result.EntryIds, Is.Not.Empty);
        }
    }

    [Test]
    public void Search_WithExistingModifierAndWrongPriorityFields_FindsNoAdditionalHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.ModifiedBy = "michael@test.ch";

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
        }

        var entries = result.EntryIds.Count();

        searchFilterParameter.CreatedByPriority = true;

        result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.EqualTo(entries));
        }
    }

    [Test]
    public void Search_WithNonExistingModifier_FindsNoHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.ModifiedBy = "louis@test.ch";

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Empty);
        }
    }

    [Test]
    public async Task Search_WithExistingModifierAndExclude_FindsNoHits()
    {
        GenerateFilterParameterAndFields(string.Empty);
        var localEntries = TestHelpers.GenerateIndexEntries(20, 20);
        foreach (var entry in localEntries)
        {
            entry.ModifiedBy = "all@test.ch";
        }
        searchFilterParameter.ModifiedBy = "all@test.ch";

        await searchRepository.ImportEntries(localEntries.ToAsyncEnumerable(), CancellationToken.None);

        var includedResult = searchRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(includedResult, Is.Not.Null);
            Assert.That(includedResult.EntryIds, Is.Not.Empty);
        }

        searchFilterParameter.ModifiedByExclude = true;
        var excludedResult = searchRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(excludedResult, Is.Not.Null);
            Assert.That(excludedResult.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithExistingAdminInfo_FindsHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.AdminInfos = [1];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
        }
    }

    [Test]
    public void Search_WithNonExistingAdminInfoAndPriority_FindsHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.AdminInfos = [666];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Empty);
        }

        searchFilterParameter.AdminInfosPriority = true;

        result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
        }
    }

    [Test]
    public void Search_WithNonExistingAdminInfo_FindsNoHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.AdminInfos = [666];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.EntryIds, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithExistingAdminInfoAndExclude_FindsNoHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.AdminInfos = [1];

        var includedResult = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(includedResult, Is.Not.Null);
            Assert.That(includedResult.EntryIds, Is.Not.Empty);
        }

        searchFilterParameter.AdminInfosPriority = true;
        searchFilterParameter.AdminInfosExclude = true;
        var excludedResult = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(excludedResult, Is.Not.Null);
            Assert.That(excludedResult.EntryIds, Is.Empty);
        }
    }

    [Test]
    public void Search_WithStatusValidated_FindsHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.Status = [Status.Validated];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
        }
    }

    [Test]
    public void Search_WithStatusValidatedAndPriority_FindsAllHits()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.Status = [Status.Validated];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);
        }

        searchFilterParameter.StatusPriority = true;

        result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
        }
    }

    [Test]
    public void Search_WithStatusValidatedAndInProgress_MatchesTotalNumberOfEntries()
    {
        GenerateFilterParameterAndFields("CSS");
        searchFilterParameter.Status = [Status.Validated, Status.InProgress];

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds, Is.Not.Empty);

            Assert.That(result.EntryIds.Count, Is.GreaterThan(100));
        }
    }

    [Test]
    public async Task Search_MultipleTerms_AreUsedInConjunction()
    {
        var data = TestHelpers.GetStaticIndexEntries();

        foreach (var indexEntry in data)
        {
            indexEntry.Terminus = $"term inus {indexEntries[0].Abbreviation}";
        }

        data.AddRange(TestHelpers.GenerateIndexEntries(200, 50));
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        GenerateFilterParameterAndFields("TeRm INUS");
        var result = searchRepository.Search(searchFilterParameter, searchFields);

        GenerateFilterParameterAndFields($"TERM {indexEntries[0].Abbreviation}");
        var result2 = searchRepository.Search(searchFilterParameter, searchFields);

        GenerateFilterParameterAndFields(indexEntries[0].Abbreviation);
        var moreResults = searchRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.TotalEntryCount, Is.EqualTo(8));
            Assert.That(result2.TotalEntryCount, Is.EqualTo(result.TotalEntryCount));
            Assert.That(result.TotalEntryCount, Is.LessThan(moreResults.TotalEntryCount));
        }
    }

    [Test]
    public async Task Search_MultipleTerms_PhraseHitsArePrioritizesOverConjunctionHits()
    {
        var data = TestHelpers.GetStaticIndexEntries();
        data[0].Terminus = "UNIQUE And Very Partial Extending Terminus";
        data[3].Terminus = "UNIQUE Super Terminus";
        data[4].Terminus = "UNIQUE Terminus";

        data.AddRange(TestHelpers.GenerateIndexEntries(40, 10));
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        GenerateFilterParameterAndFields("UNIQUE Terminus");
        var result = searchRepository.Search(searchFilterParameter, searchFields);

        var ids = result.EntryIds.ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.TotalEntryCount, Is.EqualTo(3));
            Assert.That(ids[0], Is.EqualTo(3));
            Assert.That(ids[1], Is.EqualTo(2));
            Assert.That(ids[2], Is.EqualTo(1));
        }
    }

    [TestCase(new[] { 2, 10, 7, 9 })]
    [TestCase(new[] { 9, 2, 10, 7 })]
    public async Task Search_WithEqualScores_SortsByLanguageCountDescending(int[] languageCounts)
    {
        var data = languageCounts.Select(count => CreateRankingEntry(count, languageCount: count));

        var entryIds = await ImportAndSearchRankingEntries(data);

        Assert.That(entryIds, Is.EqualTo(new[] { 10, 9, 7, 2 }));
    }

    [TestCase(new[] { 20190905, 20260128, 20250721, 20091029 })]
    [TestCase(new[] { 20091029, 20250721, 20260128, 20190905 })]
    public async Task Search_WithEqualScoresAndLanguageCounts_SortsByModifiedDescending(int[] modifiedDates)
    {
        var data = modifiedDates.Select(date => CreateRankingEntry(date, modified: new DateTime(date / 10000, date / 100 % 100, date % 100, 0, 0, 0, DateTimeKind.Utc)));

        var entryIds = await ImportAndSearchRankingEntries(data);

        Assert.That(entryIds, Is.EqualTo(new[] { 20260128, 20250721, 20190905, 20091029 }));
    }

    [Test]
    public async Task Search_WithEqualScores_PrefersLanguageCountOverModified()
    {
        List<IndexEntry> data =
        [
            CreateRankingEntry(1, languageCount: 2, modified: new DateTime(2019, 9, 5, 0, 0, 0, DateTimeKind.Utc)),
            CreateRankingEntry(2, languageCount: 5, modified: new DateTime(2009, 10, 29, 0, 0, 0, DateTimeKind.Utc)),
        ];

        var entryIds = await ImportAndSearchRankingEntries(data);

        Assert.That(entryIds, Is.EqualTo(new[] { 2, 1 }));
    }

    [TestCase("Aufsicht ")]
    [TestCase(" Aufsicht")]
    public async Task Search_WithSurroundingWhitespaceInEntry_RanksEntryAsExactMatch(string name)
    {
        List<IndexEntry> data =
        [
            CreateRankingEntry(1, languageCount: 2),
            CreateRankingEntry(2, name, languageCount: 5),
        ];

        var entryIds = await ImportAndSearchRankingEntries(data);

        Assert.That(entryIds, Is.EqualTo(new[] { 2, 1 }));
    }

    [Test]
    public async Task Search_WithEqualScoresLanguageCountsAndDates_SortsByReliabilityDescending()
    {
        List<IndexEntry> data =
        [
            CreateRankingEntry(0, reliability: Business.Domain.Models.Reliability.FirstDraft),
            CreateRankingEntry(3, reliability: Business.Domain.Models.Reliability.Verified),
            CreateRankingEntry(4, reliability: Business.Domain.Models.Reliability.Approved),
            CreateRankingEntry(1, reliability: Business.Domain.Models.Reliability.Tentative),
        ];

        var entryIds = await ImportAndSearchRankingEntries(data);

        Assert.That(entryIds, Is.EqualTo(new[] { 4, 3, 1, 0 }));
    }

    [TestCase(8, 1)]
    [TestCase(3, 3)]
    public async Task Search_WithStatusAndOfficePriority_SortsByStatusThenOfficeThenProximity(int pageSize, int pageCount)
    {
        const string longPartialMatch = "Verordnung über die Aufsicht und die Bewilligungen im Bereich der beruflichen Vorsorge";
        const Business.Domain.Models.Status inProgress = Business.Domain.Models.Status.InProgress;
        List<IndexEntry> expectedOrder =
        [
            CreateRankingEntry(1),
            CreateRankingEntry(2, "Abteilung Aufsicht"),
            CreateRankingEntry(3, longPartialMatch, languageCount: 5),
            CreateRankingEntry(4, officeId: 3, abbreviation: RankingPhrase),
            CreateRankingEntry(5, longPartialMatch, officeId: 3),
            CreateRankingEntry(6, status: inProgress, abbreviation: RankingPhrase),
            CreateRankingEntry(7, longPartialMatch, status: inProgress),
            CreateRankingEntry(8, officeId: 3, status: inProgress, abbreviation: RankingPhrase),
        ];
        await searchRepository.ImportEntries(expectedOrder.AsEnumerable().Reverse().ToAsyncEnumerable(), CancellationToken.None);
        GenerateFilterParameterAndFields(RankingPhrase);
        PrioritizeValidatedAchEntries();
        searchFilterParameter.PageSize = pageSize;

        var entryIds = new List<int>();
        for (var pageIndex = 1; pageIndex <= pageCount; pageIndex++)
        {
            searchFilterParameter.PageIndex = pageIndex;
            entryIds.AddRange(searchRepository.Search(searchFilterParameter, searchFields).EntryIds);
        }

        Assert.That(entryIds, Is.EqualTo(expectedOrder.Select(e => e.EntryId)));
    }

    [TestCase("NR", "NR; N")]
    [TestCase("nr", "N;NR")]
    [TestCase("Serien-Nr.", "Serien-Nr.")]
    public async Task Search_WithPriority_TreatsAllExactMatchesAsEquallyClose(string phrase, string abbreviation)
    {
        List<IndexEntry> data =
        [
            CreateRankingEntry(1, phrase, abbreviation: phrase, languageCount: 3),
            CreateRankingEntry(2, "Anderer Name", abbreviation: abbreviation, languageCount: 5),
            CreateRankingEntry(3, $"{phrase} {phrase} Zusatz", languageCount: 7),
        ];
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);
        GenerateFilterParameterAndFields(phrase);
        PrioritizeValidatedAchEntries();

        var result = searchRepository.Search(searchFilterParameter, searchFields);

        Assert.That(result.EntryIds, Is.EqualTo(new[] { 2, 1, 3 }));
    }

    [Test]
    public async Task Search_WithoutPriority_IgnoresStatusAndOffice()
    {
        List<IndexEntry> data =
        [
            CreateRankingEntry(1, "Abteilung Aufsicht"),
            CreateRankingEntry(2, officeId: 3, status: Business.Domain.Models.Status.InProgress),
        ];

        var entryIds = await ImportAndSearchRankingEntries(data);

        Assert.That(entryIds, Is.EqualTo(new[] { 2, 1 }));
    }

    [Test]
    public async Task Search_WithAllPriorities_SortsByPriorityOfCriteria()
    {
        var expectedOrder = Enumerable.Range(1, 9)
            .Select(id => CreateRankingEntry(id, officeId: 3, status: Business.Domain.Models.Status.InProgress, reliability: Business.Domain.Models.Reliability.FirstDraft))
            .ToList();
        expectedOrder[0].Status = Business.Domain.Models.Status.Validated;
        expectedOrder[1].Reliability = Business.Domain.Models.Reliability.Verified;
        expectedOrder[2].OfficeId = 1;
        expectedOrder[3].CollectionId = 10301;
        expectedOrder[4].Subjects = [10];
        expectedOrder[4].Domains = [100];
        expectedOrder[5].AdminInfos = [4];
        expectedOrder[6].CreatedBy = "test@test.ch";
        expectedOrder[7].ModifiedBy = "test@test.ch";
        expectedOrder[8].Modified = new DateTime(2020, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        expectedOrder.Add(CreateRankingEntry(10, officeId: 3, status: Business.Domain.Models.Status.InProgress, reliability: Business.Domain.Models.Reliability.FirstDraft, languageCount: 7));
        await searchRepository.ImportEntries(expectedOrder.AsEnumerable().Reverse().ToAsyncEnumerable(), CancellationToken.None);
        GenerateFilterParameterAndFields(RankingPhrase);
        PrioritizeValidatedAchEntries();
        searchFilterParameter.Reliability = [Reliability.Verified];
        searchFilterParameter.ReliabilityPriority = true;
        searchFilterParameter.Collections = [10301];
        searchFilterParameter.CollectionsPriority = true;
        searchFilterParameter.SubjectDomains = ["10-100"];
        searchFilterParameter.SubjectDomainsPriority = true;
        searchFilterParameter.AdminInfos = [4];
        searchFilterParameter.AdminInfosPriority = true;
        searchFilterParameter.CreatedBy = "test@test.ch";
        searchFilterParameter.CreatedByPriority = true;
        searchFilterParameter.ModifiedBy = "test@test.ch";
        searchFilterParameter.ModifiedByPriority = true;
        searchFilterParameter.ModifiedFrom = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        searchFilterParameter.ModifiedTo = new DateTime(2020, 12, 31, 0, 0, 0, DateTimeKind.Utc);
        searchFilterParameter.ModifiedPeriodPriority = true;

        var result = searchRepository.Search(searchFilterParameter, searchFields);

        Assert.That(result.EntryIds, Is.EqualTo(expectedOrder.Select(e => e.EntryId)));
    }

    [TestCaseSource(nameof(subjectAndDomainFilterTestCases))]
    public async Task Search_CanFilterSubjectsAndDomains(IEnumerable<string> subjectDomainIds, int expectedHits)
    {
        var data = TestHelpers.GetStaticIndexEntries();
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        GenerateFilterParameterAndFields("");
        searchFilterParameter.SubjectDomains = subjectDomainIds.ToArray();

        var result = searchRepository.Search(searchFilterParameter, searchFields);

        var ids = result.EntryIds.ToList();
        Assert.That(result.TotalEntryCount, Is.EqualTo(expectedHits));
        Assert.That(ids.Count, Is.EqualTo(expectedHits));
    }

    [TestCaseSource(nameof(subjectAndDomainFilterTestCases))]
    public async Task Serach_CanUsePrioritySubjectsAndDomains(IEnumerable<string> subjectDomainIds, int expectedHits)
    {
        var data = TestHelpers.GetStaticIndexEntries();
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        GenerateFilterParameterAndFields("");
        searchFilterParameter.SubjectDomains = subjectDomainIds.ToArray();
        searchFilterParameter.SubjectDomainsPriority = true;

        var result = searchRepository.Search(searchFilterParameter, searchFields);

        var ids = result.EntryIds.ToList();
        Assert.That(result.TotalEntryCount, Is.EqualTo(8));
        Assert.That(ids.Count, Is.EqualTo(8));
    }

    [Test]
    public async Task Serach_PriorityForSubjectAndDomainsWorks()
    {
        var data = TestHelpers.GetStaticIndexEntries();
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);

        GenerateFilterParameterAndFields("");
        searchFilterParameter.SubjectDomains =
        [
            "11-102", "10-101"
        ];
        searchFilterParameter.SubjectDomainsPriority = true;

        var result = searchRepository.Search(searchFilterParameter, searchFields);

        var ids = result.EntryIds.ToList();
        Assert.That(result.TotalEntryCount, Is.EqualTo(8));
        Assert.That(ids.Count, Is.EqualTo(8));
        Assert.That(ids[0], Is.EqualTo(1));
        Assert.That(ids[1], Is.EqualTo(2));
    }

    [Test]
    public void Search_WithPriorityForAllFields_FindsHits()
    {
        searchFields = new()
        {
            Terminus = true,
            Name = true,
            Abbreviation = true,
            Phraseology = true,
            Definition = true,
            Note = true,
            Context = true,
            Source = true,
            Metadata = true,
            Country = true,
            Comment = true,
        };

        searchFilterParameter = new()
        {
            StatusPriority = true,
            OfficesPriority = true,
            CollectionsPriority = true,
            LenochClassificationPriority = true,
            AdminInfosPriority = true,
            CreatedByPriority = true,
            ModifiedByPriority = true,
            ModifiedPeriodPriority = true,
            SubjectDomainsPriority = true,
            DeletedPriority = true,
            Status =
            [
                Status.Validated, Status.InProgress
            ],
            Offices =
            [
                1, 3
            ],
            Collections =
            [
                68, 10301
            ],
            LenochClassifications =
            [
                200, 300
            ],
            AdminInfos =
            [
                1, 2
            ],
            CreatedBy = "test@test.ch",
            ModifiedBy = "test@test.ch",
            ModifiedFrom = DateTime.UtcNow.AddDays(-20),
            ModifiedTo = DateTime.UtcNow.AddDays(-1),
            Phrase = "XML",
            PageIndex = 1,
            PageSize = 1000,
        };

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.InstanceOf<SearchResult>());
            Assert.That(result.TotalEntryCount, Is.GreaterThanOrEqualTo(1));
        }
    }

    [Test]
    public void Search_WithFilterForAllFields_FindsExactHit()
    {
        searchFields = new()
        {
            Terminus = true,
            Name = true,
            Abbreviation = true,
            Phraseology = true,
            Definition = true,
            Note = true,
            Context = true,
            Source = true,
            Metadata = true,
            Country = true,
            Comment = true,
        };

        searchFilterParameter = new()
        {
            Status =
            [
                (Status)indexEntries[0].Status
            ],
            Offices =
            [
                indexEntries[0].OfficeId
            ],
            Collections =
            [
                indexEntries[0].CollectionId
            ],
            LenochClassifications =
            [
                indexEntries[0].LenochClassifications[0]
            ],
            AdminInfos =
            [
                indexEntries[0].AdminInfos[0]
            ],
            CommentStatus =
            [
                string.IsNullOrWhiteSpace(indexEntries[0].Comment) ? CommentStatus.Empty : CommentStatus.Filled
            ],
            CreatedBy = indexEntries[0].CreatedBy,
            ModifiedBy = indexEntries[0].ModifiedBy,
            ModifiedFrom = indexEntries[0].Modified.AddDays(-1),
            ModifiedTo = indexEntries[0].Modified.AddDays(+1),
            Phrase = indexEntries[0].Terminus,
            PageIndex = 1,
            PageSize = 1000,
        };

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.InstanceOf<SearchResult>());
            Assert.That(result.TotalEntryCount, Is.EqualTo(1));
        }
    }

    [Test]
    public void Search_WithFilterAndPriorityCombinationForAllFields_FindsHits()
    {
        searchFields = new()
        {
            Terminus = true,
            Name = true,
            Abbreviation = true,
            Phraseology = true,
            Definition = true,
            Note = true,
            Context = true,
            Source = true,
            Metadata = true,
            Country = true,
            Comment = true,
        };

        searchFilterParameter = new()
        {
            StatusPriority = true,
            OfficesPriority = false,
            CollectionsPriority = true,
            LenochClassificationPriority = false,
            AdminInfosPriority = true,
            CreatedByPriority = false,
            ModifiedByPriority = true,
            ModifiedPeriodPriority = false,
            Status =
            [
                (Status)indexEntries[0].Status
            ],
            Offices =
            [
                indexEntries[0].OfficeId
            ],
            Collections =
            [
                indexEntries[0].CollectionId
            ],
            LenochClassifications =
            [
                indexEntries[0].LenochClassifications[0]
            ],
            AdminInfos =
            [
                indexEntries[0].AdminInfos[0]
            ],
            CommentStatus =
            [
                string.IsNullOrWhiteSpace(indexEntries[0].Comment) ? CommentStatus.Empty : CommentStatus.Filled
            ],
            CreatedBy = indexEntries[0].CreatedBy,
            ModifiedBy = indexEntries[0].ModifiedBy,
            ModifiedFrom = indexEntries[0].Modified.AddDays(-1),
            ModifiedTo = indexEntries[0].Modified.AddDays(+1),
            Phrase = indexEntries[0].Abbreviation,
            PageIndex = 1,
            PageSize = 1000,
        };

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.InstanceOf<SearchResult>());
            Assert.That(result.TotalEntryCount, Is.GreaterThanOrEqualTo(1));
        }
    }

    [Test]
    public void Search_WithReference_FindsMatchingEntry()
    {
        var entryWithReferenceId = indexEntries.First(i => i.References.Any() && !i.Deleted);

        var phrase = $"References: {entryWithReferenceId.References.First()}";

        searchFilterParameter = new()
        {
            Phrase = phrase,
            PageIndex = 1,
            PageSize = 1000,
        };
        searchFields = new()
        {
            Terminus = true,
            Name = true,
            Abbreviation = true,
            Phraseology = true,
            Definition = true,
            Note = true,
            Context = true,
            Source = true,
            Metadata = true,
            Country = true,
            Comment = true,
        };

        var result = sharedGeneratedRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.InstanceOf<SearchResult>());
            Assert.That(result.TotalEntryCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(result.EntryIds, Contains.Item(entryWithReferenceId.EntryId));
        }
    }

    [TestCase("EntryId:[1 TO ]")]
    [TestCase("\"test")]
    [TestCase("bund\\")]
    [TestCase("bund^")]
    [TestCase("bund AND OR bund")]
    [TestCase("EntryId: 1 AND")]
    [TestCase("EntryId: 1 OR")]
    public void Search_WithInvalidLuceneQuerySyntax_DoesNotThrowQueryParserException(string searchPhrase)
    {
        GenerateFilterParameterAndFields(searchPhrase);

        Assert.DoesNotThrow(() => sharedGeneratedRepository.Search(searchFilterParameter, searchFields, true));
    }

    [TestCase("EntryId:[1 TO ]")]
    [TestCase("\"test")]
    [TestCase("bund\\")]
    [TestCase("bund^")]
    [TestCase("bund AND OR bund")]
    [TestCase("EntryId: 1 AND")]
    [TestCase("EntryId: 1 OR")]
    public void Recommend_WithInvalidLuceneQuerySyntax_DoesNotThrowQueryParserException(string searchPhrase)
    {
        Assert.DoesNotThrow(() => sharedGeneratedRepository.Recommend(searchPhrase, [1, 2, 3]));
    }

    [TestCase("Gilliéron")]
    [TestCase("Gillieron")]
    public async Task Serach_ForEntryLanguageSources_ShouldFindEquivalents(string searchPhrase)
    {
        var data = TestHelpers.GetStaticIndexEntries();
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);
        GenerateFilterParameterAndFields(searchPhrase);
        searchFields.Source = true;
        var result = searchRepository.Search(searchFilterParameter, searchFields);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.TotalEntryCount, Is.EqualTo(4));
        Assert.That(result.EntryIds, Has.Member(1));
        Assert.That(result.EntryIds, Has.Member(2));
        Assert.That(result.EntryIds, Has.Member(3));
        Assert.That(result.EntryIds, Has.Member(4));
    }

    [Test]
    public async Task Serach_WithDashBeforeString_FindsHits()
    {
        var data = TestHelpers.GetStaticIndexEntries();
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);
        GenerateFilterParameterAndFields("Hundehalterinnen und -halter");

        var result = searchRepository.Search(searchFilterParameter, searchFields);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.EntryIds.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task Serach_WithDashBeforeString_FindsNoHitsWhenNotInIndex()
    {
        var data = TestHelpers.GetStaticIndexEntries();
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);
        GenerateFilterParameterAndFields("Hundehalter und -halterinnen");

        var result = searchRepository.Search(searchFilterParameter, searchFields);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.EntryIds.Count, Is.EqualTo(0));
    }

    [Test]
    public async Task Serach_WithHasMissingSourceTerminus_ShouldFindEntries()
    {
        var data = TestHelpers.GetStaticIndexEntries();
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);
        searchFilterParameter = new()
        {
            Phrase = "UNIQUE",
            PageIndex = 1,
            PageSize = 1000,
            HasMissingSource = true
        };

        searchFields = new()
        {
            Terminus = true,
            Name = false,
            Abbreviation = false,
            Phraseology = false,
            Definition = false,
            Note = false,
            Context = false,
            Source = false,
            Metadata = false,
            Country = false,
            Comment = false
        };

        var result = searchRepository.Search(searchFilterParameter, searchFields);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.EntryIds.Count, Is.EqualTo(3));

        Assert.That(result.EntryIds, Is.EquivalentTo(new[] { 4, 5, 6 }));
    }

    [TestCase(true, false, false, false, false, false, false)]
    [TestCase(false, true, false, false, false, false, false)]
    [TestCase(false, false, true, false, false, false, false)]
    [TestCase(false, false, false, true, false, false, false)]
    [TestCase(false, false, false, false, true, false, false)]
    [TestCase(false, false, false, false, false, true, false)]
    [TestCase(false, false, false, false, false, false, true)]
    public async Task Search_WithHasMissingSource_ShouldFindEntries(bool terminus, bool name, bool abbreviation, bool phraseology, bool definition, bool note, bool context)
    {
        var data = TestHelpers.GetStaticIndexEntries();
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);
        searchFilterParameter = new()
        {
            Phrase = "verified",
            PageIndex = 1,
            PageSize = 1000,
            HasMissingSource = true
        };

        searchFields = new()
        {
            Terminus = terminus,
            Name = name,
            Abbreviation = abbreviation,
            Phraseology = phraseology,
            Definition = definition,
            Note = note,
            Context = context,
            Source = true,
            Metadata = true,
            Country = true,
            Comment = true
        };

        var result = searchRepository.Search(searchFilterParameter, searchFields);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.EntryIds.Count, Is.EqualTo(1));

            Assert.That(result.EntryIds.First(), Is.EqualTo(4));
        }
    }

    private async Task<IEnumerable<int>> ImportAndSearchRankingEntries(IEnumerable<IndexEntry> data)
    {
        await searchRepository.ImportEntries(data.ToAsyncEnumerable(), CancellationToken.None);
        GenerateFilterParameterAndFields(RankingPhrase);

        return searchRepository.Search(searchFilterParameter, searchFields).EntryIds;
    }

    private static IndexEntry CreateRankingEntry(
        int entryId,
        string name = RankingPhrase,
        string abbreviation = null,
        int officeId = 1,
        Business.Domain.Models.Status status = Business.Domain.Models.Status.Validated,
        Business.Domain.Models.Reliability reliability = Business.Domain.Models.Reliability.Approved,
        int languageCount = 1,
        DateTime modified = default)
    {
        return new IndexEntry
        {
            EntryId = entryId,
            SequenceId = 1,
            LanguageId = 2,
            OfficeId = officeId,
            CollectionId = 68,
            CollectionIsActive = true,
            Status = status,
            Reliability = reliability,
            Name = name,
            Abbreviation = abbreviation,
            LanguageCount = languageCount,
            Modified = modified,
        };
    }

    private void PrioritizeValidatedAchEntries()
    {
        searchFilterParameter.Status = [Status.Validated];
        searchFilterParameter.StatusPriority = true;
        searchFilterParameter.Offices = [defaultSearchOptions.AchOfficeId];
        searchFilterParameter.OfficesPriority = true;
    }

    private static IEnumerable<IndexEntry> CreateBalancedReliabilityBackgroundEntries()
    {
        var reliabilities = Enum.GetValues<Business.Domain.Models.Reliability>();
        return Enumerable.Range(1000, 500).Select(id => new IndexEntry
        {
            EntryId = id,
            SequenceId = 1,
            LanguageId = 2,
            OfficeId = 2,
            CollectionId = 999,
            CollectionIsActive = true,
            Status = Business.Domain.Models.Status.InProgress,
            Reliability = reliabilities[id % reliabilities.Length],
            Terminus = "Background",
        });
    }

    private void ExecuteWithSearcher(Action<IndexSearcher> action)
    {
        var searcher = gateway.SearcherManager.Acquire();
        try
        {
            action(searcher);
        }
        finally
        {
            gateway.SearcherManager.Release(searcher);
        }
    }

    private void GenerateFilterParameterAndFields(string phrase)
    {
        searchFilterParameter = new()
        {
            Phrase = phrase,
            PageIndex = 1,
            PageSize = 1000,
        };

        searchFields = new()
        {
            Name = true,
            Phraseology = true,
            Abbreviation = true,
        };
    }

    private static IndexEntry GetIndexEntry(Document document)
    {
        if (!int.TryParse(document.Get(nameof(IndexEntry.EntryId)), out var entryId))
        {
            throw new FormatException($"Invalid {nameof(IndexEntry.EntryId)}.");
        }

        if (!int.TryParse(document.Get(nameof(IndexEntry.LanguageId)), out var languageId))
        {
            throw new FormatException($"Invalid {nameof(IndexEntry.LanguageId)}.");
        }

        if (!int.TryParse(document.Get(nameof(IndexEntry.SequenceId)), out var sequenceId))
        {
            throw new FormatException($"Invalid {nameof(IndexEntry.SequenceId)}.");
        }

        return new IndexEntry
        {
            EntryId = entryId,
            LanguageId = languageId,
            SequenceId = sequenceId,
            Terminus = document.Get(nameof(IndexEntry.Terminus)),
            Abbreviation = document.Get(nameof(IndexEntry.Abbreviation)),
            Name = document.Get(nameof(IndexEntry.Name)),
            Phraseology = document.Get(nameof(IndexEntry.Phraseology)),
            Definition = document.Get(nameof(IndexEntry.Definition)),
            Note = document.Get(nameof(IndexEntry.Note)),
            Context = document.Get(nameof(IndexEntry.Context)),
            Metadata = document.Get(nameof(IndexEntry.Metadata)),
            Country = document.Get(nameof(IndexEntry.Country)),
        };
    }

    private static void AssertIndexEntry(IndexEntry actual, IndexEntry expected)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(actual.EntryId, Is.EqualTo(expected.EntryId));
            Assert.That(actual.LanguageId, Is.EqualTo(expected.LanguageId));
            Assert.That(actual.SequenceId, Is.EqualTo(expected.SequenceId));
            Assert.That(actual.Terminus, Is.EqualTo(expected.Terminus));
            Assert.That(actual.Abbreviation, Is.EqualTo(expected.Abbreviation));
            Assert.That(actual.Name, Is.EqualTo(expected.Name));
            Assert.That(actual.Phraseology, Is.EqualTo(expected.Phraseology));
            Assert.That(actual.Definition, Is.EqualTo(expected.Definition));
            Assert.That(actual.Note, Is.EqualTo(expected.Note));
            Assert.That(actual.Context, Is.EqualTo(expected.Context));
            Assert.That(actual.Metadata, Is.EqualTo(expected.Metadata));
            Assert.That(actual.Country, Is.EqualTo(expected.Country));
        }
    }

    private static readonly object[] subjectAndDomainFilterTestCases =
    [
        new object[] { new[] { "10", "11" }, 5 },
        new object[] { new[] { "10" }, 2 },
        new object[] { new[] { "10-101" }, 1 },
        new object[] { new[] { "10-100", "10-101" }, 2 },
        new object[] { new[] { "11-102", "11-101" }, 2 },
        new object[] { new[] { "11-102", "11-101", "13" }, 4 }
    ];
}
