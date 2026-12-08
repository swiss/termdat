using Bk.Termdat.Business.Public.Api.Resource.Models;
using Bk.Termdat.Business.Public.Api.Resource.Validators;
using FluentValidation.TestHelper;
using NUnit.Framework;

namespace Bk.Termdat.Business.Public.Api.Tests.Resource.Validators;

[TestFixture]
internal class SearchParameterValidatorTests
{
    private SearchParameterValidator validator;

    [SetUp]
    public void SetUp()
    {
        validator = new SearchParameterValidator();
    }

    [Test]
    public void Validate_WithDefaultMaxEntryCount_ShouldNotHaveValidationError()
    {
        var model = new SearchParameter
        {
            ClassificationIds = null!,
            CollectionIds = null!,
            InLanguageCode = null!,
            OutLanguageCode = null!,
            SearchTerm = null!
        };

        var result = validator.TestValidate(model);

        result.ShouldNotHaveValidationErrorFor(m => m.MaxEntryCount);
    }

    [TestCase(-1)]
    [TestCase(1001)]
    public void Validate_WithMaxEntryCountOutOfRange_ShouldHaveValidationError(int maxEntryCount)
    {
        var model = new SearchParameter
        {
            ClassificationIds = null!,
            CollectionIds = null!,
            InLanguageCode = null!,
            OutLanguageCode = null!,
            SearchTerm = null!,
            MaxEntryCount = maxEntryCount
        };

        var result = validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(m => m.MaxEntryCount);
    }
}
