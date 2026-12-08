using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Configuration;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;
using Status = Bk.Termdat.Business.Resource.Models.Status;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class SearchStatisticServiceTests
{
    private SearchStatisticService searchStatisticService;

    private IStatisticService statisticService;
    private ILanguageRepository languageRepository;
    private readonly PrivateOptions privateOptions = new() { ConceptUriFormat = "https://example.com/{0}" };
    private readonly IOptions<PrivateOptions> privateOptionsAccessor = Substitute.For<IOptions<PrivateOptions>>();
    private IEnumerable<Language> languages;

    private SearchFilterParameter normalSearch;
    private SearchFilterParameter extendedSearch;
    private SearchFields validFields;
    private SearchFields invalidFields;

    [SetUp]
    public void SetUp()
    {
        statisticService = Substitute.For<IStatisticService>();
        languageRepository = Substitute.For<ILanguageRepository>();

        privateOptions.AchOfficeId = 1;
        privateOptionsAccessor.Value.Returns(privateOptions);

        languages = new List<Language>
        {
            new()
            {
                Id = 1,
                IsoCode = "DE",
                SortIndex = 1,
                Created = DateTime.UtcNow,
                CreatedBy = "pp",
                Modified = DateTime.UtcNow,
                ModifiedBy = "pp",
            },
            new()
            {
                Id = 2,
                IsoCode = "FR",
                SortIndex = 3,
                Created = DateTime.UtcNow,
                CreatedBy = "pp",
                Modified = DateTime.UtcNow,
                ModifiedBy = "pp",
            },
            new()
            {
                Id = 3,
                IsoCode = "IT",
                SortIndex = 4,
                Created = DateTime.UtcNow,
                CreatedBy = "pp",
                Modified = DateTime.UtcNow,
                ModifiedBy = "pp",
            },
            new()
            {
                Id = 4,
                IsoCode = "EN",
                SortIndex = 2,
                Created = DateTime.UtcNow,
                CreatedBy = "pp",
                Modified = DateTime.UtcNow,
                ModifiedBy = "pp",
            }
        };

        normalSearch = new SearchFilterParameter
        {
            Phrase = "NormalSearchIsLogged",
            Offices = [1],
            OfficesPriority = true,
            Status = [Status.Validated],
            StatusPriority = true,
            SourceLanguageIds = [1, 2, 4],
            AdminInfos = [],
            Collections = [],
            Glossaries = [],
            RelatedCollections = [],
            CommentStatus = [],
            LenochClassifications = [],
            SubjectDomains = [],
            Reliability = [],
            ReliabilityPriority = false,
        };

        extendedSearch = new SearchFilterParameter
        {
            Phrase = "ExtendedSearchWillNotBeLogged",
            Offices = [1],
            Status = [Status.Validated],
            AdminInfos = [1, 2, 3],
        };

        validFields = new SearchFields
        {
            Abbreviation = true,
            Name = true,
            Metadata = true,
            Phraseology = true,
            Terminus = true,
        };

        invalidFields = new SearchFields
        {
            Abbreviation = false,
            Name = false,
            Metadata = false,
            Phraseology = false,
            Terminus = false,
            Comment = true,
            Country = true,
            Definition = true,
            Context = true,
            Note = true,
            Source = true,
        };

        languageRepository.GetAll().Returns(languages);

        searchStatisticService = new SearchStatisticService(statisticService, languageRepository, privateOptionsAccessor);
    }

    [TearDown]
    public void TearDown()
    {
        statisticService.ClearSubstitute();
        languageRepository.ClearSubstitute();
        privateOptionsAccessor.ClearSubstitute();
    }

    [Test]
    public async Task LogUnsuccessfulSearch_WhenCalledWithValidSearch_ShouldCallStatisticService()
    {
        var summary = await searchStatisticService.LogUnsuccessfulSearch(normalSearch, validFields);

        await statisticService.Received(1).CreateOrUpdateStatistic(summary);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(summary.SearchText, Is.EqualTo("NormalSearchIsLogged"));
            Assert.That(summary.Languages, Is.EqualTo("DE, EN, FR"));
            Assert.That(summary.SearchFields, Is.EqualTo("AB, Na, Md, PH, VE"));
            Assert.That(summary.NumberOfSearches, Is.EqualTo(0));
            Assert.That(summary.DateLastSearch, Is.Not.EqualTo(new DateTime()));
        }
    }

    private static readonly TestCaseData[] unloggedSearchCases =
    [
        new TestCaseData(true, true).SetArgDisplayNames("ExtendedSearch"),
        new TestCaseData(false, false).SetArgDisplayNames("InvalidFields"),
    ];

    [TestCaseSource(nameof(unloggedSearchCases))]
    public async Task LogUnsuccessfulSearch_WhenSearchIsNotLoggable_ShouldNotCallStatisticService(
        bool useExtendedSearch,
        bool useValidFields)
    {
        var search = useExtendedSearch ? extendedSearch : normalSearch;
        var fields = useValidFields ? validFields : invalidFields;

        var summary = await searchStatisticService.LogUnsuccessfulSearch(search, fields);

        Assert.That(summary, Is.Null);
        await statisticService.DidNotReceive().CreateOrUpdateStatistic(Arg.Any<StatisticSummary>());
    }

    [Test]
    public async Task LogUnsuccessfulSearch_WhenCalledWithTwoLanguagesOneField_ShouldCallStatisticService()
    {
        normalSearch.SourceLanguageIds = new int[] { 3, 4 };

        validFields.Abbreviation = false;
        validFields.Name = false;
        validFields.Metadata = false;
        validFields.Phraseology = true;
        validFields.Terminus = false;

        var summary = await searchStatisticService.LogUnsuccessfulSearch(normalSearch, validFields);

        await statisticService.Received(1).CreateOrUpdateStatistic(summary);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(summary.SearchText, Is.EqualTo("NormalSearchIsLogged"));
            Assert.That(summary.Languages, Is.EqualTo("EN, IT"));
            Assert.That(summary.SearchFields, Is.EqualTo("PH"));
            Assert.That(summary.NumberOfSearches, Is.EqualTo(0));
            Assert.That(summary.DateLastSearch, Is.Not.EqualTo(new DateTime()));
        }
    }
}
