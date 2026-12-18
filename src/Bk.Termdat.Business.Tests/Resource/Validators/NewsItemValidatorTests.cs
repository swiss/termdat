using System;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Resource.Validators;
using FluentValidation.TestHelper;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Resource.Validators;

[TestFixture]
internal sealed class NewsItemValidatorTests
{
    private NewsItemCreateValidator createValidator;
    private NewsItemUpdateValidator updateValidator;

    [SetUp]
    public void SetUp()
    {
        createValidator = new NewsItemCreateValidator();
        updateValidator = new NewsItemUpdateValidator();
    }

    [Test]
    public void Validate_WhenRequiredFieldsAreEmpty_ShouldFailForAllLanguagesAndDates()
    {
        var model = new NewsItemCreate
        {
            TitleDe = string.Empty,
            TitleFr = string.Empty,
            TitleEn = string.Empty,
            TitleIt = string.Empty,
            TitleRm = string.Empty,
            TextDe = string.Empty,
            TextFr = string.Empty,
            TextEn = string.Empty,
            TextIt = string.Empty,
            TextRm = string.Empty,
        };

        var result = createValidator.TestValidate(model);

        using (Assert.EnterMultipleScope())
        {
            result.ShouldHaveValidationErrorFor(m => m.TitleDe);
            result.ShouldHaveValidationErrorFor(m => m.TitleFr);
            result.ShouldHaveValidationErrorFor(m => m.TitleEn);
            result.ShouldHaveValidationErrorFor(m => m.TitleIt);
            result.ShouldHaveValidationErrorFor(m => m.TitleRm);
            result.ShouldHaveValidationErrorFor(m => m.TextDe);
            result.ShouldHaveValidationErrorFor(m => m.TextFr);
            result.ShouldHaveValidationErrorFor(m => m.TextEn);
            result.ShouldHaveValidationErrorFor(m => m.TextIt);
            result.ShouldHaveValidationErrorFor(m => m.TextRm);
            result.ShouldHaveValidationErrorFor(m => m.ValidFrom);
            result.ShouldHaveValidationErrorFor(m => m.ValidTo);
        }
    }

    [Test]
    public void Validate_WhenLengthsExceedMaximum_ShouldFailForAllTitlesAndTexts()
    {
        var longTitle = new string('t', 1001);
        var longText = new string('x', 4001);
        var model = new NewsItemUpdate
        {
            Id = 1,
            TitleDe = longTitle,
            TitleFr = longTitle,
            TitleEn = longTitle,
            TitleIt = longTitle,
            TitleRm = longTitle,
            TextDe = longText,
            TextFr = longText,
            TextEn = longText,
            TextIt = longText,
            TextRm = longText,
            ValidFrom = DateTime.UtcNow,
            ValidTo = DateTime.UtcNow.AddDays(1),
        };

        var result = updateValidator.TestValidate(model);

        using (Assert.EnterMultipleScope())
        {
            result.ShouldHaveValidationErrorFor(m => m.TitleDe);
            result.ShouldHaveValidationErrorFor(m => m.TitleFr);
            result.ShouldHaveValidationErrorFor(m => m.TitleEn);
            result.ShouldHaveValidationErrorFor(m => m.TitleIt);
            result.ShouldHaveValidationErrorFor(m => m.TitleRm);
            result.ShouldHaveValidationErrorFor(m => m.TextDe);
            result.ShouldHaveValidationErrorFor(m => m.TextFr);
            result.ShouldHaveValidationErrorFor(m => m.TextEn);
            result.ShouldHaveValidationErrorFor(m => m.TextIt);
            result.ShouldHaveValidationErrorFor(m => m.TextRm);
        }
    }

    [Test]
    public void Validate_WhenAllFieldsValid_ShouldPassForCreateAndUpdate()
    {
        var createModel = new NewsItemCreate
        {
            TitleDe = "DE",
            TitleFr = "FR",
            TitleEn = "EN",
            TitleIt = "IT",
            TitleRm = "RM",
            TextDe = "Text DE",
            TextFr = "Text FR",
            TextEn = "Text EN",
            TextIt = "Text IT",
            TextRm = "Text RM",
            ValidFrom = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            ValidTo = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
        };
        var updateModel = new NewsItemUpdate
        {
            Id = 5,
            TitleDe = "DE",
            TitleFr = "FR",
            TitleEn = "EN",
            TitleIt = "IT",
            TitleRm = "RM",
            TextDe = "Text DE",
            TextFr = "Text FR",
            TextEn = "Text EN",
            TextIt = "Text IT",
            TextRm = "Text RM",
            ValidFrom = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            ValidTo = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
        };

        using (Assert.EnterMultipleScope())
        {
            createValidator.TestValidate(createModel).ShouldNotHaveAnyValidationErrors();
            updateValidator.TestValidate(updateModel).ShouldNotHaveAnyValidationErrors();
        }
    }
}
