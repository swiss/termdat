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
internal class UserAccountsControllerTests
{
    private UserAccountsController userAccountController;

    private readonly IUserAccountService userAccountService = Substitute.For<IUserAccountService>();
    private IEnumerable<UserAccountSummary> userAccounts;
    private IEnumerable<UserAccountDetail> detailedUserAccounts;
    private UserAccountDetail detailedUserAccount;

    [OneTimeSetUp]
    public void OneTimeSetup()
    {
        var summaryFaker = new Faker<UserAccountSummary>()
            .RuleFor(t => t.UserName, f => f.Random.Word());
        var detailFaker = new Faker<UserAccountDetail>()
            .RuleFor(t => t.Email, f => f.Internet.Email());
        userAccounts = Enumerable.Range(1, 8).Select(_ => summaryFaker.Generate());
        detailedUserAccount = detailFaker.Generate();
        detailedUserAccounts = Enumerable.Range(1, 8).Select(_ => detailFaker.Generate());

        userAccountService.GetAll().ReturnsForAnyArgs(userAccounts);
        userAccountService.GetAllDetails().ReturnsForAnyArgs(detailedUserAccounts);
        userAccountService.CreateOrUpdate().ReturnsForAnyArgs(detailedUserAccount);

        userAccountController = new UserAccountsController(userAccountService);
    }

    [Test]
    public async Task GetAll_WhenCalled_ReturnsUserAccounts()
    {
        var result = await userAccountController.GetAll();

        await userAccountService.Received(1).GetAll();

        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(userAccounts));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task CreateOrUpdate_WhenCalled_ReturnsAccountDetails()
    {
        var result = await userAccountController.CreateOrUpdate();

        await userAccountService.Received(1).CreateOrUpdate();

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(detailedUserAccount));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Update_WhenCalled_CallsService()
    {
        var dto = new UserAccountModification { AuthorizedCollectionIds = null!, AuthorizedGlossaryIds = null! };
        var result = await userAccountController.Update(dto);

        await userAccountService.Received(1).Update(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<OkResult>());
        }
    }

    [Test]
    public async Task GetAllDetails_WhenCalled_ReturnsDetailedUserAccounts()
    {
        var result = await userAccountController.GetAllDetails();

        await userAccountService.Received(1).GetAllDetails();

        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.EqualTo(detailedUserAccounts));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }
}
