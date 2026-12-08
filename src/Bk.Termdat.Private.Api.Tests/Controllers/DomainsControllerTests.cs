using System.Threading.Tasks;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.Private.Api.Controllers;
using Bogus;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NUnit.Framework;

namespace Bk.Termdat.Private.Api.Tests.Controllers;

internal class DomainsControllerTests
{
    private DomainsController domainController;

    private readonly IDomainService domainService = Substitute.For<IDomainService>();
    private DomainModification domainModification;
    private DomainDetail domainDetail;

    [SetUp]
    public void SetUp()
    {
        domainController = new DomainsController(domainService);
        domainModification = new DomainModification
        {
            Id = 1,
            SubjectId = 2,
            DescriptionDe = "de",
            DescriptionEn = "en",
            DescriptionFr = "fr",
            DescriptionIt = "it",
            DescriptionRm = "rm",
        };
        domainDetail = new Faker<DomainDetail>().Generate();
    }

    [Test]
    public async Task GetAllDescriptions_WhenCalled_CallsDomainService()
    {
        var result = await domainController.GetAllDescriptions();

        await domainService.Received(1).GetAllDescriptions();
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task UpdateShouldReturnBadRequestForWrongId()
    {
        var result = await domainController.Update(2, domainModification);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<BadRequestResult>());
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task Update_WithEmptyModel_ReturnsBadRequest()
    {
        var result = await domainController.Update(1, null!);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<BadRequestResult>());
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task Update_WithMatchingId_CallsDomainService()
    {
        domainService.Update(domainModification).Returns(domainDetail);
        var result = await domainController.Update(1, domainModification);

        await domainService.Received().Update(domainModification);

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(domainDetail));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Delete_WithId_DeletesDomainAndReturnsOk()
    {
        var result = await domainController.Delete(1);

        await domainService.Received(1).Delete(Arg.Is(1));
        Assert.That(result, Is.InstanceOf<OkResult>());
    }
}
