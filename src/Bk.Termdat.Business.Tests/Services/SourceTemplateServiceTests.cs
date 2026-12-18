using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Domain;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.Common.Resources;
using Bk.Termdat.CrossCutting.Exceptions;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class SourceTemplateServiceTests
{
    private readonly ISourceTemplateRepository sourceTemplateRepository = Substitute.For<ISourceTemplateRepository>();
    private readonly IUserAccountRepository userAccountRepository = Substitute.For<IUserAccountRepository>();
    private readonly IIdentityService identityService = Substitute.For<IIdentityService>();
    private readonly IMapper mapper = Substitute.For<IMapper>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private SourceTemplateService service;
    private SourceTemplateModification sourceTemplateCreate;
    private SourceTemplateModification sourceTemplateUpdate;
    private SourceTemplate sourceTemplate1;
    private SourceTemplate sourceTemplate2;
    private IList<SourceTemplate> _sourceTemplates;
    private IList<SourceTemplateSummary> sourceTemplateDetails;
    private UserAccount user;

    [SetUp]
    public void SetUp()
    {
        service = new SourceTemplateService(sourceTemplateRepository, identityService, userAccountRepository, mapper, unitOfWork);

        sourceTemplateCreate = new SourceTemplateModification()
        {
            TextDe = "Text De",
            TextFr = "Text Fr",
            TextIt = "Text It",
            TextEn = "Text En",
            TextRm = "Text Rm",
        };

        sourceTemplate1 = new SourceTemplate()
        {
            ModifiedBy = null,
            Id = 1,
            TextDe = "Text De",
            TextFr = "Text Fr",
            TextIt = "Text It",
            TextEn = "Text En",
            TextRm = "Text Rm",
            Created = new DateTime(2023, 1, 1),
            CreatedBy = "Creator"
        };

        sourceTemplateUpdate = new SourceTemplateModification()
        {
            TextDe = "Update De",
            TextFr = "Update Fr",
            TextIt = "Update It",
            TextEn = "Update En",
            TextRm = "Update Rm",
        };

        sourceTemplate2 = new SourceTemplate()
        {
            CreatedBy = null,
            Id = 2,
            TextDe = "Update De",
            TextFr = "Update Fr",
            TextIt = "Update It",
            TextEn = "Update En",
            TextRm = "Update Rm",
            Modified = new DateTime(2024, 2, 2),
            ModifiedBy = "Modifier"
        };

        _sourceTemplates = new List<SourceTemplate>()
        {
            new()
            {
                Id = 1,
                TextDe = "Text De1",
                TextFr = "Text Fr1",
                TextIt = "Text It1",
                TextEn = "Text En1",
                TextRm = "Text Rm1",
                UserId = 1,
                Created = DateTime.UtcNow.AddDays(-10),
                CreatedBy = "test@test.ch",
                Modified = DateTime.UtcNow.AddDays(-5),
                ModifiedBy = "test@test.ch"
            },
            new()
            {
                Id = 2,
                TextDe = "Text De2",
                TextFr = "Text Fr2",
                TextIt = "Text It2",
                TextEn = "Text En2",
                TextRm = "Text Rm2",
                UserId = 1,
                Created = DateTime.UtcNow.AddDays(-10),
                CreatedBy = "test@test.ch",
                Modified = DateTime.UtcNow.AddDays(-5),
                ModifiedBy = "test@test.ch"
            },
            new()
            {
                Id = 3,
                TextDe = "",
                TextFr = "Text Fr3",
                TextIt = "Text It3",
                TextEn = "Text En3",
                TextRm = "Text Rm3",
                UserId = 1,
                Created = DateTime.UtcNow.AddDays(-10),
                CreatedBy = "test@test.ch",
                Modified = DateTime.UtcNow.AddDays(-5),
                ModifiedBy = "test@test.ch"
            }
        };

        sourceTemplateDetails = new List<SourceTemplateSummary>()
        {
            new()
            {
                Id = 1,
                TextDe = "Text De1",
                TextFr = "Text Fr1",
                TextIt = "Text It1",
                TextEn = "Text En1",
                TextRm = "Text Rm1",
            },
            new()
            {
                Id = 2,
                TextDe = "",
                TextFr = "Text Fr2",
                TextIt = "Text It2",
                TextEn = "Text En2",
                TextRm = "Text Rm2",
            },
            new()
            {
                Id = 3,
                TextDe = "Text De3",
                TextFr = "Text Fr3",
                TextIt = "Text It3",
                TextEn = "Text En3",
                TextRm = "Text Rm3",
            }
        };

        user = new UserAccount
        {
            ModifiedBy = null,
            Id = 1,
            CreatedBy = "SYSTEM",
            Created = new DateTime(2026, 1, 1),
            Email = "test@test.ch"
        };

        userAccountRepository.GetByEmail(Arg.Any<string>()).Returns(user);

        mapper.Map<SourceTemplate>(sourceTemplateCreate).Returns(sourceTemplate1);
        mapper.Map<SourceTemplate>(sourceTemplateUpdate).Returns(sourceTemplate2);
        mapper.Map<IEnumerable<SourceTemplateSummary>>(_sourceTemplates).Returns(sourceTemplateDetails);
        sourceTemplateRepository.GetById(1).Returns(sourceTemplate1);
        sourceTemplateRepository.GetById(2).Returns(sourceTemplate2);
        sourceTemplateRepository.GetAll(1).Returns(_sourceTemplates);
    }

    [TearDown]
    public void TearDown()
    {
        sourceTemplateRepository.ClearSubstitute();
        userAccountRepository.ClearSubstitute();
        identityService.ClearSubstitute();
        mapper.ClearSubstitute();
        unitOfWork.ClearSubstitute();
    }

    [Test]
    public void GetAllDefaults_WhenCalled_ReturnsLocalizedDefaultsForAllLanguages()
    {
        var sourceTemplates = service.GetAllDefaults();

        Assert.That(sourceTemplates, Is.Not.Null);
        Assert.That(sourceTemplates.De, Is.InstanceOf<SourceTemplateDefault>());
        Assert.That(sourceTemplates.Fr, Is.InstanceOf<SourceTemplateDefault>());
        Assert.That(sourceTemplates.It, Is.InstanceOf<SourceTemplateDefault>());
        Assert.That(sourceTemplates.En, Is.InstanceOf<SourceTemplateDefault>());
        Assert.That(sourceTemplates.Rm, Is.InstanceOf<SourceTemplateDefault>());

        AssertSourceTemplateDefaults(sourceTemplates.De, new CultureInfo("de"));
        AssertSourceTemplateDefaults(sourceTemplates.Fr, new CultureInfo("fr"));
        AssertSourceTemplateDefaults(sourceTemplates.It, new CultureInfo("it"));
        AssertSourceTemplateDefaults(sourceTemplates.En, new CultureInfo("en"));
        AssertSourceTemplateDefaults(sourceTemplates.Rm, new CultureInfo("rm"));
    }

    private static void AssertSourceTemplateDefaults(SourceTemplateDefault sourceTemplate, CultureInfo cultureInfo)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sourceTemplate.FederalLawSr, Is.EqualTo(BackendTexts.ResourceManager.GetString(nameof(BackendTexts.SourceTemplateFederalLawSr), cultureInfo)));
            Assert.That(sourceTemplate.FederalLawAs, Is.EqualTo(BackendTexts.ResourceManager.GetString(nameof(BackendTexts.SourceTemplateFederalLawAs), cultureInfo)));
            Assert.That(sourceTemplate.FederalLawBbl, Is.EqualTo(BackendTexts.ResourceManager.GetString(nameof(BackendTexts.SourceTemplateFederalLawBbl), cultureInfo)));
            Assert.That(sourceTemplate.FederalCourt, Is.EqualTo(BackendTexts.ResourceManager.GetString(nameof(BackendTexts.SourceTemplateFederalCourt), cultureInfo)));
            Assert.That(sourceTemplate.FederalCouncilMessage, Is.EqualTo(BackendTexts.ResourceManager.GetString(nameof(BackendTexts.SourceTemplateBundesratMessage), cultureInfo)));
            Assert.That(sourceTemplate.Internet, Is.EqualTo(BackendTexts.ResourceManager.GetString(nameof(BackendTexts.SourceTemplateInternet), cultureInfo)));
        }
    }

    [Test]
    public async Task Create_WhenCalled_ShouldSucceed()
    {
        SourceTemplate createdTemplate = null;
        sourceTemplateRepository.When(x => x.Create(Arg.Any<SourceTemplate>()))
            .Do(x => createdTemplate = x.Arg<SourceTemplate>());

        await service.Create(sourceTemplateCreate);

        mapper.Received(1).Map<SourceTemplate>(sourceTemplateCreate);
        identityService.Received(1).GetCurrentEmail();
        await userAccountRepository.Received(1).GetByEmail(Arg.Any<string>());
        await sourceTemplateRepository.Received(1).Create(sourceTemplate1);
        await unitOfWork.Received(1).SaveChangesAsync();

        Assert.That(createdTemplate, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(createdTemplate.Created, Is.GreaterThanOrEqualTo(DateTime.UtcNow.AddMinutes(-1)));
            Assert.That(createdTemplate.CreatedBy, Is.EqualTo(sourceTemplate1.CreatedBy));
        }
    }

    [Test]
    public async Task Update_WhenCalled_ShouldSucceed()
    {
        SourceTemplate updatedTemplate = null;
        sourceTemplateRepository.When(x => x.Update(Arg.Any<SourceTemplate>(), Arg.Any<SourceTemplate>()))
            .Do(x => updatedTemplate = x.ArgAt<SourceTemplate>(1));

        await service.Update(1, sourceTemplateUpdate);

        mapper.Received(1).Map<SourceTemplate>(sourceTemplateUpdate);
        identityService.Received(1).GetCurrentEmail();
        await userAccountRepository.Received(1).GetByEmail(Arg.Any<string>());
        await sourceTemplateRepository.Received(1).GetById(1);

        sourceTemplateRepository.Received(1).Update(sourceTemplate1, sourceTemplate2);
        await unitOfWork.Received(1).SaveChangesAsync();

        Assert.That(updatedTemplate, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(updatedTemplate.Created, Is.EqualTo(sourceTemplate1.Created));
            Assert.That(updatedTemplate.CreatedBy, Is.EqualTo(sourceTemplate1.CreatedBy));
            Assert.That(updatedTemplate.Modified, Is.EqualTo(sourceTemplate2.Modified));
            Assert.That(updatedTemplate.ModifiedBy, Is.EqualTo(sourceTemplate2.ModifiedBy));
        }
    }

    [Test]
    public async Task Delete_WhenCalled_ShouldSucceed()
    {
        SourceTemplate deletedTemplate = null;
        sourceTemplateRepository.When(x => x.Delete(Arg.Any<SourceTemplate>()))
            .Do(x => deletedTemplate = x.Arg<SourceTemplate>());

        await service.Delete(1);

        await sourceTemplateRepository.Received(1).GetById(1);
        sourceTemplateRepository.Received(1).Delete(sourceTemplate1);
        await unitOfWork.Received(1).SaveChangesAsync();

        Assert.That(deletedTemplate, Is.Not.Null);
    }

    [Test]
    public async Task Update_WhenTemplateDoesNotExist_ShouldThrowEntityNotFoundException()
    {
        sourceTemplateRepository.GetById(999).Returns((SourceTemplate)null);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.Update(999, sourceTemplateUpdate));

        sourceTemplateRepository.DidNotReceive().Update(Arg.Any<SourceTemplate>(), Arg.Any<SourceTemplate>());
        await unitOfWork.DidNotReceive().SaveChangesAsync();
    }

    [Test]
    public async Task Delete_WhenTemplateDoesNotExist_ShouldThrowEntityNotFoundException()
    {
        sourceTemplateRepository.GetById(999).Returns((SourceTemplate)null);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.Delete(999));

        sourceTemplateRepository.DidNotReceive().Delete(Arg.Any<SourceTemplate>());
        await unitOfWork.DidNotReceive().SaveChangesAsync();
    }

    [Test]
    public Task GetAllForCurrentUser_WhenUserDoesNotExist_ShouldThrowEntityNotFoundException()
    {
        ArrangeMissingCurrentUser();

        return AssertThrowsCurrentUserNotFound(() => service.GetAllForCurrentUser());
    }

    [Test]
    public Task GetAllForCurrentUserAsText_WhenUserDoesNotExist_ShouldThrowEntityNotFoundException()
    {
        ArrangeMissingCurrentUser();

        return AssertThrowsCurrentUserNotFound(() => service.GetAllForCurrentUserAsText("de"));
    }

    [Test]
    public Task Create_WhenUserDoesNotExist_ShouldThrowEntityNotFoundException()
    {
        ArrangeMissingCurrentUser();

        return AssertThrowsCurrentUserNotFound(() => service.Create(sourceTemplateCreate));
    }

    [Test]
    public Task Update_WhenUserDoesNotExist_ShouldThrowEntityNotFoundException()
    {
        ArrangeMissingCurrentUser();

        return AssertThrowsCurrentUserNotFound(() => service.Update(1, sourceTemplateUpdate));
    }

    [Test]
    public async Task GetAllForCurrentUser_WhenCalled_ShouldReturnData()
    {
        var sourceTemplates = await service.GetAllForCurrentUser();

        identityService.Received(1).GetCurrentEmail();
        await sourceTemplateRepository.Received(1).GetAll(user.Id);
        mapper.Received(1).Map<IEnumerable<SourceTemplateSummary>>(Arg.Any<IEnumerable<SourceTemplate>>());

        Assert.That(sourceTemplates, Is.Not.Null);
        Assert.That(sourceTemplates.ToList(), Has.Count.EqualTo(3));
    }

    [Test]
    public async Task GetAllForCurrentUserAsText_WhenCalled_ShouldReturnData()
    {
        var sourceTemplates = await service.GetAllForCurrentUserAsText("de");

        identityService.Received(1).GetCurrentEmail();
        await sourceTemplateRepository.Received(1).GetAll(user.Id);

        Assert.That(sourceTemplates, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sourceTemplates.ToList(), Has.Count.EqualTo(2));
            Assert.That(sourceTemplates.First(), Is.EqualTo("Text De1"));
            Assert.That(sourceTemplates.Last(), Is.EqualTo("Text De2"));
        }
    }

    private void ArrangeMissingCurrentUser()
    {
        userAccountRepository.GetByEmail(Arg.Any<string>()).Returns((UserAccount)null);
    }

    private async Task AssertThrowsCurrentUserNotFound(Func<Task> call)
    {
        var exception = await Assert.ThrowsAsync<EntityNotFoundException>(() => call());

        Assert.That(exception.Message, Is.EqualTo(BackendTexts.CurrentUserAccountNotFound));
        await sourceTemplateRepository.DidNotReceive().Create(Arg.Any<SourceTemplate>());
        sourceTemplateRepository.DidNotReceive().Update(Arg.Any<SourceTemplate>(), Arg.Any<SourceTemplate>());
        await unitOfWork.DidNotReceive().SaveChangesAsync();
    }
}
