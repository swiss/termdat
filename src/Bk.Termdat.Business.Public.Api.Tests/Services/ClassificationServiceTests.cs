using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoFixture;
using AutoMapper;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Public.Api.Resource.Models;
using Bk.Termdat.Business.Public.Api.Services;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.CrossCutting.Exceptions;
using NSubstitute;
using NUnit.Framework;

namespace Bk.Termdat.Business.Public.Api.Tests.Services;

[TestFixture]
internal class ClassificationServiceTests
{
    private ClassificationService classificationService;
    private IMapper mapper;
    private IClassificationRepository classificationRepository;
    private ILanguageValidationService languageValidationService;
    private Fixture fixture;

    [SetUp]
    public void SetUp()
    {
        classificationRepository = Substitute.For<IClassificationRepository>();
        languageValidationService = Substitute.For<ILanguageValidationService>();
        mapper = Substitute.For<IMapper>();
        classificationService = new ClassificationService(classificationRepository, languageValidationService, mapper);

        fixture = new();
        fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
            .ForEach(b => fixture.Behaviors.Remove(b));
        fixture.Behaviors.Add(new OmitOnRecursionBehavior());
    }

    [Test]
    public async Task GetAll_WithValidLanguage_ReturnsClassificationSummaries()
    {
        var classifications = Enumerable.Range(1, 3).Select(id => new Classification
        {
            Code = null!,
            CreatedBy = null!,
            ModifiedBy = null!,
            Id = id
        });
        classificationRepository.GetAll().Returns(classifications);

        var isoCode = fixture.Create<string>();
        var languageId = fixture.Create<int>();
        languageValidationService.ValidateLanguageIsoCode(isoCode).Returns(languageId);

        var classificationSummaries = fixture.CreateMany<ClassificationSummary>();
        mapper.Map(classifications, Arg.Any<Action<IMappingOperationOptions<object, IEnumerable<ClassificationSummary>>>>())
            .Returns(classificationSummaries);

        var result = await classificationService.GetAll(isoCode);

        await classificationRepository.Received(1).GetAll();
        Assert.That(result, Is.EqualTo(classificationSummaries));
    }

    [Test]
    public async Task GetAll_WithInvalidLanguage_ThrowsBusinessValidationException()
    {
        var isoCode = fixture.Create<string>();
        languageValidationService.When(x => x.ValidateLanguageIsoCode(isoCode)).Do(_ => throw new BusinessValidationException(string.Empty, string.Empty));

        await Assert.ThrowsAsync<BusinessValidationException>(() => classificationService.GetAll(isoCode));
        await classificationRepository.DidNotReceive().GetAll();
    }

}
