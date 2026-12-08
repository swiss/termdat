using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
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
internal class LanguagesControllerTests
{
    private LanguagesController languageController;
    private IEnumerable<LanguageSummary> translations;
    private IEnumerable<LanguageDetail> languageDetails;
    private LanguageDetail languageDetail;
    private LanguageCreate languageCreate;
    private LanguageUpdate languageUpdate;

    private ILanguageService languageService;

    [OneTimeSetUp]
    public void OneTimeSetup()
    {
        languageService = Substitute.For<ILanguageService>();

        var random = new Randomizer();
        var faker = new Faker<LanguageSummary>().RuleFor(t => t.Name, _ => random.Word());
        translations = Enumerable.Range(1, 8).Select(_ => faker.Generate());

        var fakerDetail = new Faker<LanguageDetail>().RuleFor(t => t.Name, _ => random.Word());
        languageDetails = Enumerable.Range(1, 8).Select(_ => fakerDetail.Generate());

        languageDetail = fakerDetail.Generate();
        languageCreate = new Faker<LanguageCreate>().RuleFor(x => x.IsoCode, f => f.Random.String(1, 10)).Generate();
        languageUpdate = new Faker<LanguageUpdate>().RuleFor(x => x.IsoCode, f => f.Random.String(1, 10)).Generate();

        languageService.GetTranslationByIsoCode(null!).ReturnsForAnyArgs(translations);
        languageService.GetAllDetails().ReturnsForAnyArgs(languageDetails);

        languageService.GetDetail(0).ReturnsForAnyArgs(languageUpdate);

        languageController = new LanguagesController(languageService);
    }

    [Test]
    public async Task GetLanguageTranslationsForIsoCode()
    {
        var result = await languageController.GetByIsoCode("de") as OkObjectResult;
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Value, Is.EqualTo(translations));
    }

    [Test]
    public async Task GetByIsoCode_WithoutIsoCode_ReturnsBadRequest()
    {
        var result = await languageController.GetByIsoCode(null!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.AssignableFrom<BadRequestObjectResult>());
        }

        var badRequest = result as BadRequestObjectResult;

        Assert.That(badRequest, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(badRequest.StatusCode, Is.EqualTo((int)HttpStatusCode.BadRequest));
            Assert.That(badRequest.Value, Is.Not.Null);
            Assert.That(badRequest.Value, Is.AssignableFrom<ArgumentNullException>());
        }
    }

    [Test]
    public async Task GetAllDetails_WhenCalled_CallsLanguageService()
    {
        var result = await languageController.GetAllDetails();

        await languageService.Received().GetAllDetails();

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(languageDetails));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Create_WithNullRequest_ReturnsBadRequest()
    {
        var result = await languageController.Create(null!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<BadRequestResult>());
        }
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task Create_WithValidRequest_CallsLanguageService()
    {
        languageService.Create(languageCreate).Returns(languageDetail);

        var result = await languageController.Create(languageCreate);
        await languageService.Received().Create(languageCreate);
        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(languageDetail));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Update_WithNullRequest_ReturnsBadRequest()
    {
        var result = await languageController.Update(1, null!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<BadRequestResult>());
        }
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task UpdateShouldReturnBadRequestForWrongId()
    {
        languageUpdate.Id = 2;
        var result = await languageController.Update(1, languageUpdate);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<BadRequestResult>());
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task Update_WithValidRequest_CallsLanguageService()
    {
        languageService.Update(languageUpdate).Returns(languageDetail);
        languageUpdate.Id = 1;
        var result = await languageController.Update(1, languageUpdate);

        await languageService.Received().Update(languageUpdate);
        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(languageDetail));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }
}
