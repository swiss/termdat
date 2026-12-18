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
internal class CollectionServiceTest
{
    private CollectionService collectionService;
    private ICollectionRepository collectionRepository;
    private ILanguageValidationService languageValidationService;
    private IMapper mapper;
    private Fixture fixture;

    [SetUp]
    public void Setup()
    {
        fixture = new();
        fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
            .ForEach(b => fixture.Behaviors.Remove(b));
        fixture.Behaviors.Add(new OmitOnRecursionBehavior());
        collectionRepository = Substitute.For<ICollectionRepository>();
        languageValidationService = Substitute.For<ILanguageValidationService>();
        mapper = Substitute.For<IMapper>();
        collectionService = new CollectionService(collectionRepository, languageValidationService, mapper);
    }

    [Test]
    public async Task GetAllActiveApi_WithActiveCollections_ShouldReturnCollectionSummaries()
    {
        var collections = Enumerable.Range(1, 3).Select(id => new Collection
        {
            Code = null!,
            CreatedBy = null!,
            ModifiedBy = null!,
            Id = id
        });
        collectionRepository.GetAllActiveApi().Returns(collections);

        var isoCode = fixture.Create<string>();
        var languageId = fixture.Create<int>();
        languageValidationService.ValidateLanguageIsoCode(isoCode).Returns(languageId);

        var collectionSummaries = fixture.CreateMany<CollectionSummary>();
        mapper.Map(collections, Arg.Any<Action<IMappingOperationOptions<object, IEnumerable<CollectionSummary>>>>())
            .Returns(collectionSummaries);

        var result = await collectionService.GetAllActiveApi(isoCode);

        await collectionRepository.Received(1).GetAllActiveApi();
        Assert.That(result, Is.EqualTo(collectionSummaries));
    }

    [Test]
    public async Task GetAllActiveApi_WithInvalidIsoCode_ShouldThrowBusinessValidationException()
    {
        var isoCode = fixture.Create<string>();
        languageValidationService.When(x => x.ValidateLanguageIsoCode(isoCode)).Do(_ => throw new BusinessValidationException(string.Empty, string.Empty));

        await Assert.ThrowsAsync<BusinessValidationException>(() => collectionService.GetAllActiveApi(isoCode));
        await collectionRepository.DidNotReceive().GetAllActiveApi();
    }
}
