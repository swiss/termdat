using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.Private.Api.Controllers;
using Bogus;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NUnit.Framework;

namespace Bk.Termdat.Private.Api.Tests.Controllers;

[TestFixture]
internal class CollectionsControllerTests
{
    private CollectionsController collectionController;

    private readonly IAuthorizationService authorizationService = Substitute.For<IAuthorizationService>();
    private ICollectionService collectionService;
    private IEnumerable<CollectionSummary> collections;
    private IEnumerable<CollectionDetail> collectionDetails;
    private CollectionDetail collectionDetail;
    private CollectionCreate collectionCreate;
    private CollectionUpdate collectionUpdate;

    [SetUp]
    public void SetUp()
    {
        var random = new Randomizer();
        var faker = new Faker<CollectionSummary>().RuleFor(t => t.Name, _ => random.Word());
        collections = Enumerable.Range(1, 8).Select(_ => faker.Generate()).ToList();
        var fakerDetail = new Faker<CollectionDetail>().RuleFor(t => t.Name, _ => random.Word());
        collectionDetails = Enumerable.Range(1, 8).Select(_ => fakerDetail.Generate()).ToList();
        collectionDetail = fakerDetail.Generate();
        collectionCreate = new Faker<CollectionCreate>().RuleFor(x => x.Code, f => f.Random.String(1, 10)).Generate();
        collectionUpdate = new Faker<CollectionUpdate>().RuleFor(x => x.Code, f => f.Random.String(1, 10)).Generate();

        collectionService = Substitute.For<ICollectionService>();
        collectionService.GetAll().ReturnsForAnyArgs(collections);
        collectionService.GetAllForCurrentUser().ReturnsForAnyArgs(collections);
        collectionService.GetAllActive().ReturnsForAnyArgs(collections);
        collectionService.GetAllDetails().ReturnsForAnyArgs(collectionDetails);
        collectionService.GetAllForModification().ReturnsForAnyArgs(collections);
        collectionService.GetDetail(0).ReturnsForAnyArgs(collectionUpdate);
        collectionService.GetById(Arg.Any<int>()).ReturnsForAnyArgs(collectionDetails.First());

        authorizationService.IsAdmin().Returns(false);

        collectionController = new CollectionsController(collectionService, authorizationService);
    }

    [Test]
    public async Task GetAllActive_WhenCalled_ShouldCallCollectionService()
    {
        var result = await collectionController.GetAllActive();

        await collectionService.Received().GetAllActive();

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(collections));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task GetAll_WithoutAdminOrWriterOrSuperReaderRole_ShouldCallCollectionServiceAndReturnActiveCollections()
    {
        authorizationService.IsAdmin().Returns(false);
        authorizationService.IsSuperReader().Returns(false);
        authorizationService.IsWriter().Returns(false);
        var result = await collectionController.GetAll();

        await collectionService.Received().GetAllActive();

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(collections));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task GetAll_AsAdmin_ShouldCallCollectionServiceGetAll()
    {
        authorizationService.IsAdmin().Returns(true);
        var result = await collectionController.GetAll();

        await collectionService.Received().GetAll();

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(collections));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task GetAll_AsSuperReaderOrWriter_ShouldCallCollectionServiceGetAllForCurrentUser(bool isSuperReader, bool isWriter)
    {
        authorizationService.IsSuperReader().Returns(isSuperReader);
        authorizationService.IsWriter().Returns(isWriter);
        var result = await collectionController.GetAll();

        await collectionService.Received().GetAllForCurrentUser();

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(collections));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task GetAllDetails_WhenCalled_ShouldCallCollectionService()
    {
        var result = await collectionController.GetAllDetails();

        await collectionService.Received().GetAllDetails();

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(collectionDetails));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task GetDetail_WhenCalled_ShouldReturnCollectionUpdate()
    {
        var result = await collectionController.GetDetail(1);

        await collectionService.Received().GetDetail(1);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(collectionUpdate));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Create_WithNullModel_ShouldReturnBadRequest()
    {
        var result = await collectionController.Create(null!);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<BadRequestResult>());
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task Create_WithValidModel_ShouldCallCollectionService()
    {
        collectionService.Create(collectionCreate).Returns(collectionDetail);

        var result = await collectionController.Create(collectionCreate);
        await collectionService.Received().Create(collectionCreate);
        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(collectionDetail));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Update_WithEmptyForm_ShouldReturnBadRequest()
    {
        var result = await collectionController.Update(1, null!);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<BadRequestResult>());
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task UpdateShouldReturnBadRequestForWrongId()
    {
        collectionUpdate.Id = 2;
        var result = await collectionController.Update(1, collectionUpdate);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<BadRequestResult>());
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task Update_WithMatchingId_ShouldCallCollectionService()
    {
        collectionService.Update(collectionUpdate).Returns(collectionDetail);
        collectionUpdate.Id = 1;
        var result = await collectionController.Update(1, collectionUpdate);

        await collectionService.Received().Update(collectionUpdate);
        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(collectionDetail));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Delete_WithSoftFlag_ShouldDeleteCollectionWithSoftFlag(bool soft)
    {
        var result = await collectionController.Delete(1, soft);

        await collectionService.Received(1).Delete(Arg.Is(1), Arg.Is(soft));

        Assert.That(result, Is.InstanceOf<OkResult>());
    }

    [Test]
    public async Task Restore_WhenCalled_ShouldReturnRestoredCollection()
    {
        var result = await collectionController.Restore(1);

        await collectionService.Received(1).Restore(Arg.Is(1));
        await collectionService.Received(1).GetById(Arg.Is(1));

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(collectionDetails.First()));
        }
    }

    [Test]
    public async Task GetCollectionsForModification_WhenCalled_ReturnsModificationCollections()
    {
        var result = await collectionController.GetCollectionsForModification();

        await collectionService.Received(1).GetAllForModification();

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(collections));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }
}
