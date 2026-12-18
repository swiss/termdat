using System.Linq;
using System.Threading.Tasks;
using AutoFixture;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Public.Api.Services;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.CrossCutting.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace Bk.Termdat.Business.Public.Api.Tests.Services;

[TestFixture]
internal class LanguageValidationServiceTests
{
    private LanguageValidationService languageValidationService;
    private ILanguageRepository languageRepository;

    private Fixture fixture;

    [SetUp]
    public void SetUp()
    {
        fixture = new();
        fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
            .ForEach(b => fixture.Behaviors.Remove(b));
        fixture.Behaviors.Add(new OmitOnRecursionBehavior());

        languageRepository = Substitute.For<ILanguageRepository>();

        languageValidationService = new LanguageValidationService(languageRepository);
    }

    [Test]
    public async Task ValidateLanguageIsoCode_WithValidIsoCode_ReturnsId()
    {
        var languages = fixture.CreateMany<Language>().ToList();
        var languageIsoCode = fixture.Create<string>();
        languages.First().IsoCode = languageIsoCode;

        languageRepository.GetAllForValidation().Returns(languages);

        var languageId = await languageValidationService.ValidateLanguageIsoCode(languageIsoCode);

        Assert.That(languageId, Is.EqualTo(languages.First().Id));
    }

    [Test]
    public async Task ValidateLanguageIsoCode_WithUnknownIsoCode_ThrowsBusinessValidationException()
    {
        var languages = fixture.CreateMany<Language>().ToList();
        var languageIsoCode = fixture.Create<string>();

        languageRepository.GetAllForValidation().Returns(languages);

        await Assert.ThrowsAsync<BusinessValidationException>(() => languageValidationService.ValidateLanguageIsoCode(languageIsoCode));
    }
}
