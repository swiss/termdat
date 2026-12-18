using System;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Resource.Validators;
using Bogus;
using FluentValidation.TestHelper;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Resource.Validators;

[TestFixture]
internal class EntryLanguageDetailValidatorTests
{
    private EntryLanguageDetailValidator validator;

    [SetUp]
    public void SetUp()
    {
        validator = new EntryLanguageDetailValidator();
    }

    [Test]
    public void Validate_WhenMaximumLengthExceeded_ShouldHaveErrors()
    {
        var faker = new Faker();
        var model = new EntryModificationLanguageDetail
        {
            Terminus = faker.Random.String2(4001),
            TerminusSource = faker.Random.String2(4001),
            Name = faker.Random.String2(4001),
            NameSource = faker.Random.String2(4001),
            Abbreviation = faker.Random.String2(4001),
            AbbreviationSource = faker.Random.String2(4001),
            Phraseology = faker.Random.String2(4001),
            PhraseologySource = faker.Random.String2(4001),
            Definition = faker.Random.String2(4001),
            DefinitionSource = faker.Random.String2(4001),
            Note = faker.Random.String2(4001),
            NoteSource = faker.Random.String2(4001),
            Context = faker.Random.String2(4001),
            ContextSource = faker.Random.String2(4001),
            Country = faker.Random.String2(4001),
            Metadata = faker.Random.String2(4001),
            MetadataSource = faker.Random.String2(4001),
        };

        var result = validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Terminus);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.TerminusSource);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Name);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.NameSource);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Abbreviation);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.AbbreviationSource);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Phraseology);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.PhraseologySource);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Definition);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.DefinitionSource);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Note);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.NoteSource);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Context);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.ContextSource);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Country);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Metadata);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.MetadataSource);
    }

    [Test]
    public void Validate_LanguageIdEmpty_HasValidationErrorForLanguageId()
    {
        var model = new EntryLanguageDetail
        {
            NoteTooltips = null,
            LanguageId = default
        };

        var result = validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.LanguageId);
    }

    private static readonly TestCaseData[] termFieldSetters =
    [
        TermFieldCase(nameof(EntryLanguageDetail.Terminus), (model, value) => model.Terminus = value),
        TermFieldCase(nameof(EntryLanguageDetail.Name), (model, value) => model.Name = value),
        TermFieldCase(nameof(EntryLanguageDetail.Abbreviation), (model, value) => model.Abbreviation = value),
        TermFieldCase(nameof(EntryLanguageDetail.Phraseology), (model, value) => model.Phraseology = value),
    ];

    [TestCaseSource(nameof(termFieldSetters))]
    public void Validate_OnlyOneTermFieldSet_IsValid(Action<EntryLanguageDetail, string> setTermField)
    {
        var faker = new Faker();
        var model = new EntryLanguageDetail
        {
            NoteTooltips = null,
            LanguageId = 1
        };
        setTermField(model, faker.Hacker.Noun());

        var result = validator.TestValidate(model);

        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void Validate_TerminusNameAbbreviationAndPhraseologySet_IsValid()
    {
        var faker = new Faker();
        var model = new EntryLanguageDetail
        {
            NoteTooltips = null,
            LanguageId = 1,
            Terminus = faker.Hacker.Noun(),
            Name = faker.Hacker.Noun(),
            Abbreviation = faker.Hacker.Noun(),
            Phraseology = faker.Hacker.Noun()
        };

        var result = validator.TestValidate(model);

        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void Validate_NoTerminusNameAbbreviationOrPhraseologySet_HasValidationError()
    {
        var faker = new Faker();
        var model = new EntryLanguageDetail
        {
            NoteTooltips = null,
            Definition = faker.Hacker.Noun(),
            Note = faker.Hacker.Noun(),
            Context = faker.Hacker.Noun(),
            Country = faker.Hacker.Noun(),
            Metadata = faker.Hacker.Noun()
        };

        var result = validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail);
    }

    [Test]
    public void Validate_OnlySourcesSet_HasValidationErrorsForSourcedFields()
    {
        var faker = new Faker();
        var model = new EntryLanguageDetail
        {
            NoteTooltips = null,
            Sequence = 1,
            TerminusSource = faker.Hacker.Noun(),
            NameSource = faker.Hacker.Noun(),
            AbbreviationSource = faker.Hacker.Noun(),
            PhraseologySource = faker.Hacker.Noun(),
            DefinitionSource = faker.Hacker.Noun(),
            NoteSource = faker.Hacker.Noun(),
            ContextSource = faker.Hacker.Noun(),
            MetadataSource = faker.Hacker.Noun()
        };

        var result = validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Terminus);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Name);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Abbreviation);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Phraseology);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Definition);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Note);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Context);
        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Metadata);
    }

    [Test]
    public void Validate_DefinitionSetOnSynonym2_HasValidationErrorForDefinition()
    {
        var faker = new Faker();
        var model = new EntryLanguageDetail
        {
            NoteTooltips = null,
            Definition = faker.Hacker.Noun(),
            Sequence = 2,
            LanguageId = 6,
        };

        var result = validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(languageDetail => languageDetail.Definition);
    }

    private static readonly TestCaseData[] sourceFieldSetters =
    [
        SourceFieldCase(nameof(EntryLanguageDetail.TerminusSource), nameof(EntryLanguageDetail.Terminus),
            (model, value) => model.TerminusSource = value),
        SourceFieldCase(nameof(EntryLanguageDetail.NameSource), nameof(EntryLanguageDetail.Name),
            (model, value) => model.NameSource = value),
        SourceFieldCase(nameof(EntryLanguageDetail.AbbreviationSource), nameof(EntryLanguageDetail.Abbreviation),
            (model, value) => model.AbbreviationSource = value),
        SourceFieldCase(nameof(EntryLanguageDetail.PhraseologySource), nameof(EntryLanguageDetail.Phraseology),
            (model, value) => model.PhraseologySource = value),
        SourceFieldCase($"{nameof(EntryLanguageDetail.DefinitionSource)} on Sequence 1", nameof(EntryLanguageDetail.Definition),
            (model, value) =>
            {
                model.DefinitionSource = value;
                model.Sequence = 1;
            }),
        SourceFieldCase(nameof(EntryLanguageDetail.NoteSource), nameof(EntryLanguageDetail.Note),
            (model, value) => model.NoteSource = value),
        SourceFieldCase(nameof(EntryLanguageDetail.ContextSource), nameof(EntryLanguageDetail.Context),
            (model, value) => model.ContextSource = value),
        SourceFieldCase(nameof(EntryLanguageDetail.MetadataSource), nameof(EntryLanguageDetail.Metadata),
            (model, value) => model.MetadataSource = value),
    ];

    [TestCaseSource(nameof(sourceFieldSetters))]
    public void Validate_OnlySourceSet_HasValidationErrorForField(
        Action<EntryLanguageDetail, string> setSourceField,
        string expectedPropertyName)
    {
        var faker = new Faker();
        var model = new EntryLanguageDetail
        {
            NoteTooltips = null
        };
        setSourceField(model, faker.Hacker.Noun());

        var result = validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(expectedPropertyName);
    }

    private static TestCaseData TermFieldCase(string displayName, Action<EntryLanguageDetail, string> setTermField) =>
        new TestCaseData(setTermField).SetArgDisplayNames(displayName);

    private static TestCaseData SourceFieldCase(
        string displayName,
        string expectedPropertyName,
        Action<EntryLanguageDetail, string> setSourceField) =>
        new TestCaseData(setSourceField, expectedPropertyName).SetArgDisplayNames(displayName);
}
