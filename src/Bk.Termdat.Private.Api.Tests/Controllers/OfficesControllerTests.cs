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
internal class OfficesControllerTests
{
    private OfficesController officeController;

    private readonly IOfficeService officeService = Substitute.For<IOfficeService>();
    private IEnumerable<OfficeSummary> offices;
    private IEnumerable<OfficeDetail> officeDetails;
    private OfficeCreate officeCreate;
    private OfficeUpdate officeUpdate;

    [OneTimeSetUp]
    public void OneTimeSetup()
    {
        var random = new Randomizer();
        var faker = new Faker<OfficeSummary>().RuleFor(t => t.Name, _ => random.Word());
        offices = Enumerable.Range(1, 8).Select(_ => faker.Generate());

        var fakerDetails = new Faker<OfficeDetail>().RuleFor(t => t.Name, _ => random.Word());
        officeDetails = Enumerable.Range(1, 8).Select(_ => fakerDetails.Generate()).ToList();

        officeCreate = new Faker<OfficeCreate>().RuleFor(o => o.Code, _ => random.String(1, 5));
        officeUpdate = new Faker<OfficeUpdate>().RuleFor(o => o.Code, _ => random.String(1, 5)).RuleFor(o => o.Id, _ => random.Number(1, 5000));

        officeService.GetAll().ReturnsForAnyArgs(offices);
        officeService.GetAllDetails().ReturnsForAnyArgs(officeDetails);
        officeService.GetDetails(1).Returns(officeUpdate);
        officeController = new OfficesController(officeService);
    }

    [Test]
    public async Task Create_WithNull_ShouldReturnBadRequest()
    {
        var result = await officeController.Create(null!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<BadRequestResult>());
        }
    }

    [Test]
    public async Task Create_WithValidData_ShouldReturnOkResult()
    {
        var officeDetail = officeDetails.First();
        officeService.Create(officeCreate).Returns(officeDetail);

        var result = await officeController.Create(officeCreate);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.InstanceOf<OfficeDetail>());
            var detail = response.Value as OfficeDetail;
            Assert.That(detail, Is.EqualTo(officeDetail));
        }
    }

    [Test]
    public async Task Update_WithNull_ShouldReturnBadRequest()
    {
        var result = await officeController.Update(1, null!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<BadRequestResult>());
        }
    }

    [Test]
    public async Task Update_WithValidData_ShouldReturnOkResult()
    {
        var officeDetail = officeDetails.First();
        officeService.Update(officeUpdate).Returns(officeDetail);

        var result = await officeController.Update(officeUpdate.Id, officeUpdate);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.InstanceOf<OfficeDetail>());
            var detail = response.Value as OfficeDetail;
            Assert.That(detail, Is.EqualTo(officeDetail));
        }
    }

    [Test]
    public async Task GetAll_WhenCalled_ShouldCallOfficeService()
    {
        var result = await officeController.GetAll();

        await officeService.Received().GetAll();

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(offices));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task GetDetails_WhenCalled_ShouldCallOfficeService()
    {
        var result = await officeController.GetDetails(1);

        await officeService.Received().GetDetails(1);

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(officeUpdate));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task GetAllDetails_WhenCalled_ShouldCallOfficeService()
    {
        var result = await officeController.GetAllDetails();

        await officeService.Received().GetAllDetails();

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(officeDetails));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Delete_WhenCalled_ShouldCallOfficeServiceAndReturnOk()
    {
        var result = await officeController.Delete(1);

        await officeService.Received().Delete(Arg.Is(1));

        Assert.That(result, Is.InstanceOf<OkResult>());
    }
}
