using System.Collections.Generic;
using System.Threading.Tasks;
using Bk.Termdat.Common.Api.ModelBinder;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Bk.Termdat.Common.Api.Tests.ModelBinder;

[TestFixture]
internal class StringSanitizerModelBinderTests
{
    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase("Te\u0001st", "Test")]
    [TestCase("Te\u0002st", "Test")]
    [TestCase("Te\u0003st", "Test")]
    [TestCase("Te\u0004st", "Test")]
    [TestCase("Te\u0005st", "Test")]
    [TestCase("Te\u0006st", "Test")]
    [TestCase("Te\u0007st", "Test")]
    [TestCase("Te\u0008st", "Test")]
    [TestCase("Te\u000Cst", "Test")]
    [TestCase("Te\u000Est", "Test")]
    [TestCase("Te\u000Fst", "Test")]
    [TestCase("Te\u0010st", "Test")]
    [TestCase("Te\u0011st", "Test")]
    [TestCase("Te\u0012st", "Test")]
    [TestCase("Te\u0013st", "Test")]
    [TestCase("Te\u0014st", "Test")]
    [TestCase("Te\u0015st", "Test")]
    [TestCase("Te\u0016st", "Test")]
    [TestCase("Te\u0017st", "Test")]
    [TestCase("Te\u0018st", "Test")]
    [TestCase("Te\u0019st", "Test")]
    [TestCase("Te\u001Ast", "Test")]
    [TestCase("Te\u001Bst", "Test")]
    [TestCase("Te\u001Cst", "Test")]
    [TestCase("Te\u001Dst", "Test")]
    [TestCase("Te\u001Est", "Test")]
    [TestCase("Te\u001Fst", "Test")]
    [TestCase("Test", "Test")]
    [TestCase("Over\u0001\u0002\u0003\u0004\u0005\u0006\u0007\u0008kill", "Overkill")]
    public async Task BindModelAsync_WithInput_ShouldReturnSanitizedString(string? value, string? expected)
    {
        var context = new DefaultModelBindingContext
        {
            ModelName = "test_model_name",
            ValueProvider = new SimpleValueProvider(new Dictionary<string, string> { { "test_model_name", value! } }),
            ModelMetadata = new EmptyModelMetadataProvider().GetMetadataForType(typeof(string))
        };

        var binder = new StringSanitizerModelBinder();

        await binder.BindModelAsync(context);
        var result = context.Result;

        Assert.That(result.Model, Is.EqualTo(expected));
    }

    private class SimpleValueProvider : IValueProvider
    {
        private readonly Dictionary<string, string> _values;

        public SimpleValueProvider(Dictionary<string, string> values)
        {
            _values = values;
        }

        public bool ContainsPrefix(string prefix)
        {
            return _values.ContainsKey(prefix);
        }

        public ValueProviderResult GetValue(string key)
        {
            if (_values.TryGetValue(key, out var value))
            {
                return new ValueProviderResult(value);
            }

            return ValueProviderResult.None;
        }
    }
}
