using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bk.Termdat.Business.Mapping;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;
using DomainModels = Bk.Termdat.Business.Domain.Models;

namespace Bk.Termdat.Business.Tests.Mapping;

[TestFixture]
internal class LanguageNewsTranslationMapperTests
{
    private LanguageNewsTranslationMapper mapper;
    private ILanguageRepository languageRepository;
    private List<DomainModels.Language> languages;

    [SetUp]
    public void Setup()
    {
        languages = new()
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, IsoCode = "DE" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, IsoCode = "EN" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 3, IsoCode = "FR" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 4, IsoCode = "IT" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 5, IsoCode = "RM" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 6, IsoCode = "ES" },
        };

        languageRepository = Substitute.For<ILanguageRepository>();
        languageRepository.GetAll().Returns(languages);
        mapper = new LanguageNewsTranslationMapper(languageRepository);
    }

    [TearDown]
    public void TearDown()
    {
        languageRepository.ClearSubstitute();
    }

    [Test]
    public async Task Map_WhenTranslationsExist_ShouldReturnTranslations()
    {
        languageRepository.GetAll().Returns(new List<DomainModels.Language>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, IsoCode = "de" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, IsoCode = "fr" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 3, IsoCode = "es" }
        });

        var source = new NewsItemCreate
        {
            TitleDe = "Titel",
            TextDe = "Text",
            TitleFr = "Titre",
            TextFr = "Texte",
            TitleIt = "Titolo",
            TextIt = "Texto",
            TitleEn = "Title",
            TextEn = "Text",
            TitleRm = "Titel",
            TextRm = "Text",
        };

        var result = (await mapper.Map(source)).ToList();

        Assert.That(result.Count, Is.EqualTo(2));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result[0].LanguageId, Is.EqualTo(1));
            Assert.That(result[0].Title, Is.EqualTo("Titel"));
            Assert.That(result[0].Text, Is.EqualTo("Text"));

            Assert.That(result[1].LanguageId, Is.EqualTo(2));
            Assert.That(result[1].Title, Is.EqualTo("Titre"));
            Assert.That(result[1].Text, Is.EqualTo("Texte"));
        }
    }

    [Test]
    public void MapTranslationsTo_WhenCalled_ShouldPopulateDestination()
    {
        var destination = new NewsItemUpdate()
        {
            TitleDe = "Titel",
            TextDe = "Text",
            TitleFr = "Titre",
            TextFr = "Texte",
            TitleIt = "Titolo",
            TextIt = "Texto",
            TitleEn = "Title",
            TextEn = "Text",
            TitleRm = "Titel",
            TextRm = "Text",
        };

        mapper.MapTranslationsTo(
        [
            new()
            {
                Language = new DomainModels.Language { CreatedBy = null, ModifiedBy = null, IsoCode = "de" },
                Title = "Titel",
                Text = "Text"
            },
            new()
            {
                Language = new DomainModels.Language { CreatedBy = null, ModifiedBy = null, IsoCode = "fr" },
                Title = "Titre",
                Text = "Texte"
            }
        ], destination);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(destination.TitleDe, Is.EqualTo("Titel"));
            Assert.That(destination.TextDe, Is.EqualTo("Text"));

            Assert.That(destination.TitleFr, Is.EqualTo("Titre"));
            Assert.That(destination.TextFr, Is.EqualTo("Texte"));
        }
    }

    [Test]
    public async Task Map_WhenTranslationIsEmpty_ShouldNotReturnTranslation()
    {
        languageRepository.GetAll().Returns(new List<DomainModels.Language>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, IsoCode = "de" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, IsoCode = "fr" }
        });

        var source = new NewsItemCreate
        {
            TitleDe = "Titel",
            TextDe = "Text",
            TitleFr = null,
            TextFr = null,
            TitleIt = null,
            TextIt = null,
            TitleEn = null,
            TextEn = null,
            TitleRm = null,
            TextRm = null,
        };

        var result = (await mapper.Map(source)).ToList();

        Assert.That(result.Count, Is.EqualTo(1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result[0].LanguageId, Is.EqualTo(1));
            Assert.That(result[0].Title, Is.EqualTo("Titel"));
            Assert.That(result[0].Text, Is.EqualTo("Text"));
        }
    }

    [TestCase("Titel", null)]
    [TestCase(null, "Text")]
    public async Task Map_WhenOnlyTitleOrTextIsSet_ThrowsArgumentException(string title, string text)
    {
        var source = new NewsItemCreate
        {
            TitleDe = title,
            TextDe = text,
            TitleFr = null,
            TextFr = null,
            TitleIt = null,
            TextIt = null,
            TitleEn = null,
            TextEn = null,
            TitleRm = null,
            TextRm = null,
        };

        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            _ = (await mapper.Map(source)).ToList();
        });
    }

    [Test]
    public async Task Map_WithUnsupportedLanguages_ReturnsOnlySupportedTranslations()
    {
        languageRepository.GetAll().Returns(new List<DomainModels.Language>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, IsoCode = "de" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, IsoCode = "es" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 3, IsoCode = "pt" }
        });

        var source = new NewsItemCreate
        {
            TitleDe = "Titel",
            TextDe = "Text",
            TitleFr = "Titre",
            TextFr = "Texte",
            TitleIt = "Titolo",
            TextIt = "Texto",
            TitleEn = "Title",
            TextEn = "Text",
            TitleRm = "Titel",
            TextRm = "Text",
        };

        var result = (await mapper.Map(source)).ToList();

        Assert.That(result.Count, Is.EqualTo(1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result[0].LanguageId, Is.EqualTo(1));
            Assert.That(result[0].Title, Is.EqualTo("Titel"));
            Assert.That(result[0].Text, Is.EqualTo("Text"));
        }
    }

    [Test]
    public void MapTranslationsTo_WithUnsupportedLanguage_DoesNotPopulateDestination()
    {
        var destination = new NewsItemUpdate()
        {
            TitleDe = string.Empty,
            TextDe = string.Empty,
            TitleFr = string.Empty,
            TextFr = string.Empty,
            TitleIt = string.Empty,
            TextIt = string.Empty,
            TitleEn = string.Empty,
            TextEn = string.Empty,
            TitleRm = string.Empty,
            TextRm = string.Empty,
        };

        mapper.MapTranslationsTo(
        [
            new DomainModels.NewsItemTranslation
            {
                Language = new DomainModels.Language
                {
                    CreatedBy = null,
                    ModifiedBy = null,
                    IsoCode = "es"
                },
                Title = "Titulo",
                Text = "Texto"
            }
        ],
        destination);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(destination.TitleDe, Is.Empty);
            Assert.That(destination.TextDe, Is.Empty);

            Assert.That(destination.TitleFr, Is.Empty);
            Assert.That(destination.TextFr, Is.Empty);

            Assert.That(destination.TitleIt, Is.Empty);
            Assert.That(destination.TextIt, Is.Empty);

            Assert.That(destination.TitleRm, Is.Empty);
            Assert.That(destination.TextRm, Is.Empty);

            Assert.That(destination.TitleEn, Is.Empty);
            Assert.That(destination.TextEn, Is.Empty);
        }
    }
}
