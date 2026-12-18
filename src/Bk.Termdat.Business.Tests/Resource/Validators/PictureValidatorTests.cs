using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Resource.Validators;
using FluentValidation.TestHelper;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Resource.Validators;

[TestFixture]
internal sealed class PictureValidatorTests
{
    private PictureValidator validator;

    [SetUp]
    public void SetUp()
    {
        validator = new PictureValidator();
    }

    [Test]
    public void Validate_WhenAllDescriptionsEmpty_ShouldFailMinimalFieldsRule()
    {
        var model = new PictureDetail();

        var result = validator.TestValidate(model);

        Assert.That(result.IsValid, Is.False);
    }

    [TestCase("de")]
    [TestCase("en")]
    [TestCase("fr")]
    [TestCase("it")]
    [TestCase("rm")]
    public void Validate_WhenAtLeastOneDescriptionIsProvided_ShouldBeValid(string language)
    {
        var model = new PictureDetail
        {
            DescriptionDe = language == "de" ? "Beschreibung" : null,
            DescriptionEn = language == "en" ? "Description" : null,
            DescriptionFr = language == "fr" ? "Description" : null,
            DescriptionIt = language == "it" ? "Descrizione" : null,
            DescriptionRm = language == "rm" ? "Descripziun" : null,
        };

        var result = validator.TestValidate(model);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void Validate_WhenDescriptionsAndSourcesExceedMaxLength_ShouldHaveErrorsForAllFields()
    {
        var tooLong = new string('a', 4001);
        var model = new PictureDetail
        {
            DescriptionDe = tooLong,
            DescriptionEn = tooLong,
            DescriptionFr = tooLong,
            DescriptionIt = tooLong,
            DescriptionRm = tooLong,
            SourceDe = tooLong,
            SourceEn = tooLong,
            SourceFr = tooLong,
            SourceIt = tooLong,
            SourceRm = tooLong,
        };

        var result = validator.TestValidate(model);

        using (Assert.EnterMultipleScope())
        {
            result.ShouldHaveValidationErrorFor(p => p.DescriptionDe);
            result.ShouldHaveValidationErrorFor(p => p.DescriptionEn);
            result.ShouldHaveValidationErrorFor(p => p.DescriptionFr);
            result.ShouldHaveValidationErrorFor(p => p.DescriptionIt);
            result.ShouldHaveValidationErrorFor(p => p.DescriptionRm);
            result.ShouldHaveValidationErrorFor(p => p.SourceDe);
            result.ShouldHaveValidationErrorFor(p => p.SourceEn);
            result.ShouldHaveValidationErrorFor(p => p.SourceFr);
            result.ShouldHaveValidationErrorFor(p => p.SourceIt);
            result.ShouldHaveValidationErrorFor(p => p.SourceRm);
        }
    }
}
