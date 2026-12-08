using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class NoteSubCodeTranslationServiceTests
{
    private NoteSubCodeTranslationService service;
    private INoteSubCodeRepository noteSubCodeRepository;
    private ICultureService cultureService;

    [SetUp]
    public void SetUp()
    {
        noteSubCodeRepository = Substitute.For<INoteSubCodeRepository>();
        cultureService = Substitute.For<ICultureService>();
        cultureService.GetCurrentIsoCode().Returns("DE");

        service = new NoteSubCodeTranslationService(
            noteSubCodeRepository,
            Substitute.For<IMemoryCache>(),
            cultureService);
    }

    [TearDown]
    public void TearDown()
    {
        noteSubCodeRepository.ClearSubstitute();
    }

    [Test]
    public void GetTooltips_WhenNoteIsNullOrWhitespace_ShouldReturnEmptyList()
    {
        var result = service.GetTooltips(null);

        Assert.That(result, Is.Empty);
    }

    [TestCase("FR")]
    [TestCase("ZZ")]
    [TestCase("de-CH")]
    public void GetTooltips_WhenNoTranslationForCurrentLanguage_ShouldFallbackToEnglish(string currentIsoCode)
    {
        noteSubCodeRepository
            .GetTranslations()
            .Returns([
                new NoteSubCodeTranslation
                {
                    Name = "English tooltip",
                    LanguageId = 3,
                    Language = new Language { CreatedBy = null, ModifiedBy = null, Id = 3, IsoCode = "EN" },
                    NoteSubCode = new NoteSubCode
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        Code = "ABC",
                    }
                }]);

        cultureService.GetCurrentIsoCode().Returns(currentIsoCode);

        var result = service.GetTooltips("ABC: apple");

        Assert.That(result[0].Tooltip, Is.EqualTo("English tooltip"));
    }

    [Test]
    public void GetTooltips_WhenUiCultureUsesRegionalGerman_ShouldResolveGermanTranslation()
    {
        noteSubCodeRepository
            .GetTranslations()
            .Returns([
                new NoteSubCodeTranslation
                {
                    Name = "German tooltip",
                    LanguageId = 1,
                    Language = new Language { CreatedBy = null, ModifiedBy = null, Id = 1, IsoCode = "DE" },
                    NoteSubCode = new NoteSubCode
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        Code = "ABC",
                    }
                },
                new NoteSubCodeTranslation
                {
                    Name = "English tooltip",
                    LanguageId = 3,
                    Language = new Language { CreatedBy = null, ModifiedBy = null, Id = 3, IsoCode = "EN" },
                    NoteSubCode = new NoteSubCode
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        Code = "ABC",
                    }
                }]);

        cultureService.GetCurrentIsoCode().Returns("de-CH");

        var result = service.GetTooltips("ABC: apple");

        Assert.That(result[0].Tooltip, Is.EqualTo("German tooltip"));
    }

    [Test]
    public void GetTooltips_WhenMultipleCodes_ShouldReturnTooltipForEachCode()
    {
        noteSubCodeRepository
            .GetTranslations()
            .Returns([
                new NoteSubCodeTranslation
                {
                    Name = "Deutsch Apfel tooltip",
                    LanguageId = 1,
                    Language = new Language { CreatedBy = null, ModifiedBy = null, Id = 1, IsoCode = "DE" },
                    NoteSubCode = new NoteSubCode
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        Code = "ABC",
                    }
                },
                new NoteSubCodeTranslation
                {
                    Name = "Deutsch Birne tooltip",
                    LanguageId = 1,
                    Language = new Language { CreatedBy = null, ModifiedBy = null, Id = 1, IsoCode = "DE" },
                    NoteSubCode = new NoteSubCode
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        Code = "DEF",
                    }
                }]);

        cultureService.GetCurrentIsoCode().Returns("DE");

        var result = service.GetTooltips("ABC: apple; DEF: pear");

        Assert.That(result, Has.Count.EqualTo(2));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result[0].Code, Is.EqualTo("ABC"));
            Assert.That(result[1].Code, Is.EqualTo("DEF"));
            Assert.That(result[0].Tooltip, Is.EqualTo("Deutsch Apfel tooltip"));
            Assert.That(result[1].Tooltip, Is.EqualTo("Deutsch Birne tooltip"));
        }
    }

    private static readonly TestCaseData[] singleValidCodeNotes =
    [
        new TestCaseData("ABC: apple").SetArgDisplayNames("ValidCode"),
        new TestCaseData("ABC: text KORTE: value").SetArgDisplayNames("IgnoresInvalidPattern"),
        new TestCaseData(" abc : apple ").SetArgDisplayNames("NormalizesCode"),
    ];

    [TestCaseSource(nameof(singleValidCodeNotes))]
    public void GetTooltips_WithSingleValidCode_ShouldReturnItsTooltip(string note)
    {
        const string tooltip = "German tooltip";
        noteSubCodeRepository
            .GetTranslations()
            .Returns([
                new NoteSubCodeTranslation
                {
                    Name = tooltip,
                    LanguageId = 1,
                    Language = new Language { CreatedBy = null, ModifiedBy = null, Id = 1, IsoCode = "DE" },
                    NoteSubCode = new NoteSubCode
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        Code = "ABC",
                    }
                }]);

        var result = service.GetTooltips(note);

        Assert.That(result, Has.Count.EqualTo(1));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result[0].Code, Is.EqualTo("ABC"));
            Assert.That(result[0].Tooltip, Is.EqualTo(tooltip));
        }
    }

    [Test]
    public void GetTooltips_ShouldReturnNullTooltip()
    {
        noteSubCodeRepository
            .GetTranslations()
            .Returns([]);

        var result = service.GetTooltips("ABC: apple");

        Assert.That(result[0].Tooltip, Is.Null);
    }
}
