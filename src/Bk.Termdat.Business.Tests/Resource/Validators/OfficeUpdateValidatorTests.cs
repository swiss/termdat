using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Resource.Validators;
using Bogus;
using FluentValidation.TestHelper;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Resource.Validators;

[TestFixture]
internal class OfficeUpdateValidatorTests
{
    private OfficeUpdateValidator validator;

    [SetUp]
    public void Setup()
    {
        validator = new OfficeUpdateValidator();
    }

    [Test]
    public void Validate_WithEmptyModel_HasValidationErrors()
    {
        var model = new OfficeUpdate
        {
            Code = null,
            DescriptionDe = null,
            DescriptionEn = null,
            DescriptionFr = null,
            DescriptionIt = null,
            DescriptionRm = null
        };

        var result = validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(m => m.Id);
        result.ShouldHaveValidationErrorFor(m => m.Code);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionDe);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionFr);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionIt);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionRm);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionEn);
    }

    [Test]
    public void Validate_WhenCodeExceedsMaxLength_HasValidationError()
    {
        var faker = new Faker();
        var model = new OfficeUpdate
        {
            DescriptionDe = null,
            DescriptionEn = null,
            DescriptionFr = null,
            DescriptionIt = null,
            DescriptionRm = null,
            Code = faker.Random.String2(6)
        };

        var result = validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(m => m.Code);
    }

    [Test]
    public void Validate_WhenDescriptionExceedsMaxLength_ShouldHaveErrors()
    {
        var faker = new Faker();
        var model = new OfficeUpdate
        {
            Code = faker.Random.String2(1, 5),
            DescriptionDe = faker.Random.String2(1001, 1002),
            DescriptionFr = faker.Random.String2(1001, 1002),
            DescriptionEn = faker.Random.String2(1001, 1002),
            DescriptionIt = faker.Random.String2(1001, 1002),
            DescriptionRm = faker.Random.String2(1001, 1002),
        };

        var result = validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(m => m.Code);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionDe);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionFr);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionIt);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionRm);
        result.ShouldHaveValidationErrorFor(m => m.DescriptionEn);
    }

    [Test]
    public void Validate_WithValidModel_ShouldBeValid()
    {
        var faker = new Faker();
        var model = new OfficeUpdate
        {
            Code = faker.Random.String2(1, 5),
            DescriptionDe = faker.Random.String2(1, 100),
            DescriptionFr = faker.Random.String2(1, 100),
            DescriptionEn = faker.Random.String2(1, 100),
            DescriptionIt = faker.Random.String2(1, 100),
            DescriptionRm = faker.Random.String2(1, 100),
        };

        var result = validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(m => m.Code);
        result.ShouldNotHaveValidationErrorFor(m => m.DescriptionRm);
        result.ShouldNotHaveValidationErrorFor(m => m.DescriptionFr);
        result.ShouldNotHaveValidationErrorFor(m => m.DescriptionIt);
        result.ShouldNotHaveValidationErrorFor(m => m.DescriptionRm);
        result.ShouldNotHaveValidationErrorFor(m => m.DescriptionEn);
    }
}
