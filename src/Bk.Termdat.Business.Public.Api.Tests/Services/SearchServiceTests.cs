using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoFixture;
using AutoMapper;
using Bk.Termdat.Business.Clients;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Public.Api.Resource.Models;
using Bk.Termdat.Business.Public.Api.Services;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.CrossCutting.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NUnit.Framework;
using PrivateApiResourceModels = Bk.Termdat.Business.Resource.Models;

namespace Bk.Termdat.Business.Public.Api.Tests.Services;

[TestFixture]
internal class SearchServiceTests
{
    private SearchService searchService;
    private IEntryRepository entryRepository;
    private ICollectionRepository collectionRepository;
    private IClassificationRepository classificationRepository;
    private ILanguageValidationService languageValidationService;
    private ISearchApiClient searchApiClient;
    private IMapper mapper;
    private IOptions<PublicApiOptions> publicApiOptionsAccessor;
    private ILogger<SearchService> logger;

    private Fixture fixture;
    private PublicApiOptions publicApiOptions;

    [SetUp]
    public void SetUp()
    {
        fixture = new();
        fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
            .ForEach(b => fixture.Behaviors.Remove(b));
        fixture.Behaviors.Add(new OmitOnRecursionBehavior());

        entryRepository = Substitute.For<IEntryRepository>();
        collectionRepository = Substitute.For<ICollectionRepository>();
        classificationRepository = Substitute.For<IClassificationRepository>();
        languageValidationService = Substitute.For<ILanguageValidationService>();
        searchApiClient = Substitute.For<ISearchApiClient>();
        mapper = Substitute.For<IMapper>();

        publicApiOptionsAccessor = Substitute.For<IOptions<PublicApiOptions>>();
        publicApiOptions = fixture.Create<PublicApiOptions>();
        publicApiOptionsAccessor.Value.Returns(publicApiOptions);

        logger = Substitute.For<ILogger<SearchService>>();
        searchService = new SearchService(
            entryRepository,
            collectionRepository,
            classificationRepository,
            languageValidationService,
            searchApiClient,
            mapper,
            publicApiOptionsAccessor,
            logger);
    }

    private static readonly TestCaseData[] returnTypeCases =
    [
        ReturnTypeCase(ReturnType.Detail, (repository, ids) => repository.GetByIdsForApiDetail(ids)),
        ReturnTypeCase(ReturnType.Summary, (repository, ids) => repository.GetByIdsForApiSummary(ids)),
    ];

    private static TestCaseData ReturnTypeCase(
        ReturnType returnType,
        Func<IEntryRepository, IEnumerable<int>, Task<IEnumerable<Entry>>> getEntriesByIds)
    {
        return new TestCaseData(returnType, getEntriesByIds).SetArgDisplayNames(returnType.ToString());
    }

    [TestCaseSource(nameof(returnTypeCases))]
    public async Task Search_ForReturnType_ReturnsResults(
        ReturnType returnType,
        Func<IEntryRepository, IEnumerable<int>, Task<IEnumerable<Entry>>> getEntriesByIds)
    {
        var search = ArrangeSearch(returnType);

        var entries = PublicApiTestData.CreateEntries();
        getEntriesByIds(entryRepository, search.SearchResult.EntryIds).Returns(entries);

        var entryDetails = PublicApiTestData.CreateEntryDetails();
        mapper.Map<IEnumerable<EntryDetail>>(null, null)
            .ReturnsForAnyArgs(entryDetails);

        var result = await searchService.Search(search.SearchParameter);

        await searchApiClient.Received(1).Search(search.SearchFilterParameter, search.SearchFields);
        await getEntriesByIds(entryRepository.Received(1), search.SearchResult.EntryIds);
        await languageValidationService.Received(1).ValidateLanguageIsoCode(search.SearchParameter.OutLanguageCode);
        await languageValidationService.Received(1).ValidateLanguageIsoCode(search.SearchParameter.InLanguageCode);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(search.SearchFilterParameter.SourceLanguageIds, Is.EquivalentTo(new[] { search.LanguageIdIn }));
            Assert.That(search.SearchFilterParameter.Offices, Is.EquivalentTo(publicApiOptions.DefaultOfficeIds));
            Assert.That(result, Is.EqualTo(entryDetails));
        }
    }

    [Test]
    public async Task Search_ForDetail_FiltersTranslations()
    {
        var search = ArrangeSearch(ReturnType.Detail);

        var entries = PublicApiTestData.CreateEntries();
        entryRepository.GetByIdsForApiDetail(search.SearchResult.EntryIds).Returns(entries);

        var inOutOrMax = 0;
        var inLanguages = 0;
        var outLanguages = 0;
        var otherLanguages = 0;
        foreach (var t in entries.SelectMany(e => e.Translations))
        {
            switch (inOutOrMax % 3)
            {
                case 0:
                    t.LanguageId = search.LanguageIdIn;
                    inLanguages++;
                    break;
                case 1:
                    t.LanguageId = search.LanguageIdOut;
                    outLanguages++;
                    break;
                default:
                    t.LanguageId = int.MaxValue;
                    otherLanguages++;
                    break;
            }

            inOutOrMax++;
        }

        Assert.That(otherLanguages, Is.Positive);

        await searchService.Search(search.SearchParameter);

        var translations = entries.SelectMany(e => e.Translations).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(translations.Count(t => t.LanguageId == search.LanguageIdIn), Is.EqualTo(inLanguages));
            Assert.That(translations.Count(t => t.LanguageId == search.LanguageIdOut), Is.EqualTo(outLanguages));
            Assert.That(translations, Has.None.Matches<EntryLanguage>(t => t?.LanguageId == int.MaxValue));
        }
    }

    [TestCase(false, false, false, false, false, false, false, false, false, false, false)]
    [TestCase(true, false, false, false, false, false, false, false, false, false, false)]
    [TestCase(false, true, false, false, false, false, false, false, false, false, false)]
    [TestCase(false, false, true, false, false, false, false, false, false, false, false)]
    [TestCase(false, false, false, true, false, false, false, false, false, false, false)]
    [TestCase(false, false, false, false, true, false, false, false, false, false, false)]
    [TestCase(false, false, false, false, false, true, false, false, false, false, false)]
    [TestCase(false, false, false, false, false, false, true, false, false, false, false)]
    [TestCase(false, false, false, false, false, false, false, true, false, false, false)]
    [TestCase(false, false, false, false, false, false, false, false, true, false, false)]
    [TestCase(false, false, false, false, false, false, false, false, false, true, false)]
    [TestCase(false, false, false, false, false, false, false, false, false, false, true)]
    [TestCase(true, true, true, true, true, true, true, true, true, true, true)]
    public async Task Search_SummaryWithSelectedSearchFields_ReturnsHitsOfSelectedFields(
        bool terminus,
        bool name,
        bool abbreviation,
        bool phraseology,
        bool definition,
        bool note,
        bool context,
        bool source,
        bool metadata,
        bool country,
        bool comment)
    {
        var searchFields = new PrivateApiResourceModels.SearchFields
        {
            Terminus = terminus,
            Name = name,
            Abbreviation = abbreviation,
            Phraseology = phraseology,
            Definition = definition,
            Note = note,
            Context = context,
            Source = source,
            Metadata = metadata,
            Country = country,
            Comment = comment
        };
        var search = ArrangeSearch(ReturnType.Summary, searchFields);

        var entryId = default(int);
        var entries = PublicApiTestData.CreateEntries();
        entries.ForEach(e =>
        {
            e.Id = entryId++;
        });
        entryRepository.GetByIdsForApiSummary(search.SearchResult.EntryIds).Returns(entries);

        entryId = default;
        var entryDetails = PublicApiTestData.CreateEntryDetails();
        entryDetails.ForEach(e =>
        {
            e.Id = entryId++;
        });

        mapper.Map<IEnumerable<EntryDetail>>(null, null)
            .ReturnsForAnyArgs(entryDetails);

        (bool Searched, string Key, string Prefix)[] expectedHitFields =
        [
            (terminus, "terminus", "Terminus"),
            (name, "name", "Name"),
            (abbreviation, "abbreviation", "Abbreviation"),
            (phraseology, "phraseology", "Phraseology"),
            (definition, "definition", "Definition"),
            (note, "note", "Note"),
            (context, "context", "Context"),
            (source, "abbreviationsource", "AbbreviationSource"),
            (source, "contextsource", "ContextSource"),
            (source, "definitionsource", "DefinitionSource"),
            (source, "metadatasource", "MetadataSource"),
            (source, "notesource", "NoteSource"),
            (source, "namesource", "NameSource"),
            (source, "phraseologysource", "PhraseologySource"),
            (source, "terminussource", "TerminusSource"),
            (metadata, "metadata", "Metadata"),
            (country, "country", "Country"),
        ];

        var result = (await searchService.Search(search.SearchParameter)).ToList();

        await searchApiClient.Received(1).Search(search.SearchFilterParameter, searchFields);
        await entryRepository.Received(1).GetByIdsForApiSummary(search.SearchResult.EntryIds);
        await languageValidationService.Received(1).ValidateLanguageIsoCode(search.SearchParameter.OutLanguageCode);
        await languageValidationService.Received(1).ValidateLanguageIsoCode(search.SearchParameter.InLanguageCode);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(search.SearchFilterParameter.SourceLanguageIds, Is.EquivalentTo(new[] { search.LanguageIdIn }));
            Assert.That(search.SearchFilterParameter.Offices, Is.EquivalentTo(publicApiOptions.DefaultOfficeIds));
            Assert.That(result, Is.EqualTo(entryDetails));
            foreach (var (searched, key, prefix) in expectedHitFields)
            {
                if (searched)
                {
                    Assert.That(result, Has.All.Matches(HasHit(key, prefix)), key);
                }
                else
                {
                    Assert.That(result, Has.None.Matches(HasHit(key, prefix)), key);
                }
            }
            // The entry comment is internal and must never be returned as a hit, even if the comment field was searched
            Assert.That(result, Has.All.Matches<EntryDetail>(r => r?.Hits?.All(h => !h.ContainsKey("comment")) == true));
        }
    }

    private static Predicate<EntryDetail?> HasHit(string key, string prefix)
    {
        return entry => entry?.Hits?.Any(hit => hit.Any(field =>
            field.Key.Equals(key, StringComparison.Ordinal)
            && field.Value.StartsWith(prefix, StringComparison.Ordinal))) == true;
    }

    private SearchArrangement ArrangeSearch(ReturnType returnType, PrivateApiResourceModels.SearchFields? searchFields = null)
    {
        var searchParameter = fixture.Create<SearchParameter>();
        searchParameter.ReturnType = returnType;

        collectionRepository.GetAllActiveApi().Returns(searchParameter.CollectionIds.Select(id => new Collection
        {
            Code = null!,
            CreatedBy = null!,
            ModifiedBy = null!,
            Id = id
        }));
        var classifications = searchParameter.ClassificationIds.Select(id => new Classification
        {
            CreatedBy = null!,
            ModifiedBy = null!,
            Id = id,
            Code = fixture.Create<string>()
        }).ToList();
        classifications.First().Code = publicApiOptions.DefaultVariaClassification;
        classificationRepository.GetAll().Returns(classifications);

        var searchFilterParameter = fixture.Create<PrivateApiResourceModels.SearchFilterParameter>();
        mapper.Map<PrivateApiResourceModels.SearchFilterParameter>(searchParameter).Returns(searchFilterParameter);
        searchFields ??= fixture.Create<PrivateApiResourceModels.SearchFields>();
        mapper.Map<PrivateApiResourceModels.SearchFields>(searchParameter.Field).Returns(searchFields);

        var languageIdIn = fixture.Create<int>();
        var languageIdOut = fixture.Create<int>();
        languageValidationService.ValidateLanguageIsoCode(searchParameter.InLanguageCode).Returns(languageIdIn);
        languageValidationService.ValidateLanguageIsoCode(searchParameter.OutLanguageCode).Returns(languageIdOut);

        var searchResult = fixture.Create<PrivateApiResourceModels.SearchResult>();
        searchApiClient.Search(searchFilterParameter, searchFields).Returns(searchResult);

        return new SearchArrangement
        {
            SearchParameter = searchParameter,
            SearchFilterParameter = searchFilterParameter,
            SearchFields = searchFields,
            LanguageIdIn = languageIdIn,
            LanguageIdOut = languageIdOut,
            SearchResult = searchResult,
        };
    }

    private sealed record SearchArrangement
    {
        public required SearchParameter SearchParameter { get; init; }

        public required PrivateApiResourceModels.SearchFilterParameter SearchFilterParameter { get; init; }

        public required PrivateApiResourceModels.SearchFields SearchFields { get; init; }

        public required int LanguageIdIn { get; init; }

        public required int LanguageIdOut { get; init; }

        public required PrivateApiResourceModels.SearchResult SearchResult { get; init; }
    }
}
