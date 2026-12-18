using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoFixture;
using AutoMapper;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Public.Api.Resource.Models;
using Bk.Termdat.Business.Public.Api.Services;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.CrossCutting.Configuration;
using Bk.Termdat.CrossCutting.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NUnit.Framework;

namespace Bk.Termdat.Business.Public.Api.Tests.Services;

[TestFixture]
internal class EntryServiceTests
{
    private EntryService entryService;
    private IEntryRepository entryRepository;
    private ILanguageValidationService languageValidationService;
    private IOptions<PublicApiOptions> publicApiOptionsAccessor;
    private IMapper mapper;
    private ILogger<EntryService> logger;

    private Fixture fixture;
    private PublicApiOptions publicApiOptions;

    [SetUp]
    public void Setup()
    {
        fixture = new();
        fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
            .ForEach(b => fixture.Behaviors.Remove(b));
        fixture.Behaviors.Add(new OmitOnRecursionBehavior());

        entryRepository = Substitute.For<IEntryRepository>();
        languageValidationService = Substitute.For<ILanguageValidationService>();
        mapper = Substitute.For<IMapper>();
        logger = Substitute.For<ILogger<EntryService>>();

        publicApiOptionsAccessor = Substitute.For<IOptions<PublicApiOptions>>();
        publicApiOptions = fixture.Create<PublicApiOptions>();
        publicApiOptions.MaximumEntryIds = 100;
        publicApiOptionsAccessor.Value.Returns(publicApiOptions);

        entryService = new EntryService(entryRepository, languageValidationService, publicApiOptionsAccessor, mapper, logger);
    }


    [Test]
    public async Task GetByIds_WithValidEntries_ShouldReturnEntries()
    {
        var entries = GenerateEntries();
        entries.ForEach(e =>
        {
            e.Collection.ActiveApi = true;
            e.OfficeId = publicApiOptions.DefaultOfficeIds.First();
        });
        var mappedEntryDetails = fixture.CreateMany<EntryDetail>();
        mapper.Map<IEnumerable<EntryDetail>>(null, null)
            .ReturnsForAnyArgs(mappedEntryDetails);
        var entryIds = fixture.CreateMany<int>().ToArray();

        entryRepository.GetByIdsForApiDetail(entryIds).Returns(entries);

        var languageIdIn = fixture.Create<int>();
        var languageIdOut = fixture.Create<int>();
        var inLanguageIsoCode = fixture.Create<string>();
        var outLanguageIsoCode = fixture.Create<string>();
        languageValidationService.ValidateLanguageIsoCode(inLanguageIsoCode).Returns(languageIdIn);
        languageValidationService.ValidateLanguageIsoCode(outLanguageIsoCode).Returns(languageIdOut);

        var result = (await entryService.GetByIds(entryIds, inLanguageIsoCode, outLanguageIsoCode)).ToList();

        await entryRepository.Received(1).GetByIdsForApiDetail(entryIds);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.Not.Empty);
            Assert.That(result, Is.EqualTo(mappedEntryDetails));
        }
    }

    [Test]
    public async Task GetByIds_WithMultipleLanguages_ShouldFilterTranslations()
    {
        var entries = GenerateEntries();
        entries.ForEach(e =>
        {
            e.Collection.ActiveApi = true;
            e.OfficeId = publicApiOptions.DefaultOfficeIds.First();
        });
        var entryIds = fixture.CreateMany<int>().ToArray();

        entryRepository.GetByIdsForApiDetail(entryIds).Returns(entries);

        var languageIdIn = fixture.Create<int>();
        var languageIdOut = fixture.Create<int>();
        var inLanguageIsoCode = fixture.Create<string>();
        var outLanguageIsoCode = fixture.Create<string>();
        languageValidationService.ValidateLanguageIsoCode(inLanguageIsoCode).Returns(languageIdIn);
        languageValidationService.ValidateLanguageIsoCode(outLanguageIsoCode).Returns(languageIdOut);

        var inOutOrMax = 0;
        var inLanguages = 0;
        var outLanguages = 0;
        foreach (var t in entries.SelectMany(e => e.Translations))
        {
            switch (inOutOrMax % 3)
            {
                case 0:
                    t.LanguageId = languageIdIn;
                    inLanguages++;
                    break;
                case 1:
                    t.LanguageId = languageIdOut;
                    outLanguages++;
                    break;
                default:
                    t.LanguageId = int.MaxValue;
                    break;
            }

            inOutOrMax++;
        }

        Assert.That(entries.SelectMany(e => e.Translations).Select(t => t.LanguageId), Has.Some.EqualTo(int.MaxValue));

        await entryService.GetByIds(entryIds, inLanguageIsoCode, outLanguageIsoCode);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entries.SelectMany(e => e.Translations).Count(t => t.LanguageId == languageIdIn), Is.EqualTo(inLanguages));
            Assert.That(entries.SelectMany(e => e.Translations).Count(t => t.LanguageId == languageIdOut), Is.EqualTo(outLanguages));
            Assert.That(entries.SelectMany(e => e.Translations).Select(t => t.LanguageId), Has.None.EqualTo(int.MaxValue));
        }
    }

    private static readonly TestCaseData[] notPublishedEntryCases =
    [
        NotPublishedEntryCase("NonActiveApiCollection", (entry, _) => entry.Collection.ActiveApi = false),
        NotPublishedEntryCase("NonDefaultOfficeId", (entry, options) => entry.OfficeId = options.DefaultOfficeIds.Max() + 1),
        NotPublishedEntryCase("NotValidated", (entry, _) => entry.Status = Status.InProgress),
        NotPublishedEntryCase("Deleted", (entry, _) => entry.Deleted = true),
    ];

    private static TestCaseData NotPublishedEntryCase(string name, Action<Entry, PublicApiOptions> makeNotPublished)
    {
        return new TestCaseData(makeNotPublished).SetArgDisplayNames(name);
    }

    [TestCaseSource(nameof(notPublishedEntryCases))]
    public async Task GetByIds_WithNotPublishedEntries_ShouldFilterOutEntries(Action<Entry, PublicApiOptions> makeNotPublished)
    {
        var entries = GenerateEntries();
        entries.ForEach(e =>
        {
            e.Collection.ActiveApi = true;
            e.OfficeId = publicApiOptions.DefaultOfficeIds.First();
            makeNotPublished(e, publicApiOptions);
        });
        List<Entry>? mappedEntries = null;
        mapper.WhenForAnyArgs(x => x.Map<IEnumerable<EntryDetail>>(null, null))
            .Do(x => mappedEntries = ((x[0] as IEnumerable<Entry>) ?? Array.Empty<Entry>()).ToList());
        var entryIds = fixture.CreateMany<int>().ToArray();

        entryRepository.GetByIdsForApiDetail(entryIds).Returns(entries);

        var languageIdIn = fixture.Create<int>();
        var languageIdOut = fixture.Create<int>();
        var inLanguageIsoCode = fixture.Create<string>();
        var outLanguageIsoCode = fixture.Create<string>();
        languageValidationService.ValidateLanguageIsoCode(inLanguageIsoCode).Returns(languageIdIn);
        languageValidationService.ValidateLanguageIsoCode(outLanguageIsoCode).Returns(languageIdOut);

        await entryService.GetByIds(entryIds, inLanguageIsoCode, outLanguageIsoCode);

        Assert.That(mappedEntries, Is.Not.Null);
        Assert.That(mappedEntries, Is.Empty);
    }

    private static List<Entry> GenerateEntries()
    {
        return Enumerable.Range(1, 3).Select(id => new Entry
        {
            CreatedBy = null!,
            ModifiedBy = null!,
            Id = id,
            Status = Status.Validated,
            Collection = new Collection { Code = null!, CreatedBy = null!, ModifiedBy = null! },
            Translations = Enumerable.Range(1, 3).Select(lid => new EntryLanguage
            {
                Id = lid,
                Language = new Language { CreatedBy = null!, ModifiedBy = null!, IsoCode = null! }
            }).ToList()

        }).ToList();
    }


    [Test]
    public async Task GetByIds_WithTooManyIds_ThrowsBusinessValidationException()
    {
        var entryIds = Enumerable.Range(1, publicApiOptions.MaximumEntryIds + 1).ToArray();

        var inLanguageIsoCode = fixture.Create<string>();
        var outLanguageIsoCode = fixture.Create<string>();

        await Assert.ThrowsAsync<BusinessValidationException>(() => entryService.GetByIds(entryIds, inLanguageIsoCode, outLanguageIsoCode));
    }

}
