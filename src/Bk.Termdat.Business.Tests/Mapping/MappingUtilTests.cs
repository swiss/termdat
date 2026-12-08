using System;
using System.Collections.Generic;
using AutoMapper;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Mapping;
using NSubstitute;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Mapping;

internal class MappingUtilTests
{
    private static readonly TestCaseData[] languageMissingCases =
    [
        new TestCaseData((Func<List<IEntityTranslation>>)(() => null))
            .SetArgDisplayNames("NullTranslations"),
        new TestCaseData(() => CreateTranslations(true, false))
            .SetArgDisplayNames("OneTranslationWithoutLanguage"),
    ];

    [TestCaseSource(nameof(languageMissingCases))]
    public void AssertTranslationsLanguageNotNull_LanguageMissing_ThrowsException(
        Func<List<IEntityTranslation>> createTranslations)
    {
        var translations = createTranslations();

        Assert.Throws<AutoMapperMappingException>(() => MappingUtil.AssertTranslationsLanguageNotNull(translations));
    }

    [Test]
    public void AssertTranslationsLanguageNotNull_AllLanguagesSet_DoesNotThrow()
    {
        var translations = CreateTranslations(true, true);

        Assert.DoesNotThrow(() => MappingUtil.AssertTranslationsLanguageNotNull(translations));
    }

    private static List<IEntityTranslation> CreateTranslations(params bool[] hasLanguage)
    {
        var translations = new List<IEntityTranslation>();
        foreach (var withLanguage in hasLanguage)
        {
            var translation = Substitute.For<IEntityTranslation>();
            if (withLanguage)
            {
                translation.Language.ReturnsForAnyArgs(new Language { CreatedBy = null, ModifiedBy = null, IsoCode = null });
            }

            translations.Add(translation);
        }

        return translations;
    }
}
