using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Resource.Validators;
using Bogus;
using FluentValidation.TestHelper;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Resource.Validators;

[TestFixture]
internal class GlossaryCreateValidatorTests
{
    private GlossaryCreateValidator validator;

    [SetUp]
    public void Setup()
    {
        validator = new GlossaryCreateValidator();
    }

    [Test]
    public void Validate_WithEmptyModel_HasValidationErrors()
    {
        var model = new GlossaryCreate
        {
            Code = null,
            DescriptionDe = null,
            DescriptionEn = null,
            DescriptionFr = null,
            DescriptionIt = null,
            DescriptionRm = null
        };

        var result = validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(m => m.Code);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionDe);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionFr);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionEn);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionIt);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionRm);
    }

    [Test]
    public void Validate_WithCodeExceedingMaxLength_HasValidationError()
    {
        var faker = new Faker();
        var model = new GlossaryCreate
        {
            DescriptionDe = null,
            DescriptionEn = null,
            DescriptionFr = null,
            DescriptionIt = null,
            DescriptionRm = null,
            Code = faker.Random.String2(11)
        };

        var result = validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(m => m.Code);
    }

    [Test]
    public void Validate_WhenDescriptionExceedsMaxLength_ShouldHaveErrors()
    {
        var faker = new Faker();
        var model = new GlossaryCreate
        {
            Code = faker.Random.String2(1, 5),
            DescriptionDe = faker.Random.String2(1001, 1002),
            DescriptionFr = faker.Random.String2(1001, 1002),
            DescriptionEn = faker.Random.String2(1001, 1002),
            DescriptionIt = faker.Random.String2(1001, 1002),
            DescriptionRm = faker.Random.String2(1001, 1002),
            Description = faker.Random.String2(1001, 1002),
        };

        var result = validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(m => m.Code);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionDe);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionFr);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionIt);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionRm);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionEn);
        result.ShouldHaveValidationErrorFor(m => m.Description);
    }

    [Test]
    public void Validate_WithValidModel_ShouldBeValid()
    {
        var faker = new Faker();
        var model = new GlossaryCreate
        {
            Code = faker.Random.String2(1, 10),
            DescriptionDe = faker.Random.String2(1, 200),
            DescriptionFr = faker.Random.String2(1, 200),
            DescriptionEn = faker.Random.String2(1, 200),
            DescriptionIt = faker.Random.String2(1, 200),
            DescriptionRm = faker.Random.String2(1, 200),
            Description = faker.Random.String2(1, 200)
        };

        var result = validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(m => m.Code);
        result.ShouldNotHaveValidationErrorFor(m => m.DescriptionDe);
        result.ShouldNotHaveValidationErrorFor(m => m.DescriptionFr);
        result.ShouldNotHaveValidationErrorFor(m => m.DescriptionEn);
        result.ShouldNotHaveValidationErrorFor(m => m.DescriptionIt);
        result.ShouldNotHaveValidationErrorFor(m => m.DescriptionRm);
        result.ShouldNotHaveValidationErrorFor(m => m.Description);
    }
}
