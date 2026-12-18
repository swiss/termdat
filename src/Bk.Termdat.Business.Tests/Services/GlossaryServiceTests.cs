using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Clients;
using Bk.Termdat.Business.Domain;
using Bk.Termdat.Business.Domain.Projections;
using Bk.Termdat.Business.Mapping;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Exceptions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;
using DomainModels = Bk.Termdat.Business.Domain.Models;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class GlossaryServiceTests
{
    private GlossaryService glossaryService;
    private IGlossaryRepository glossaryRepository;
    private IMapper mapper;
    private IEntryRepository entryRepository;
    private IIdentityService identityService;
    private IAuthorizationService authorizationService;
    private ISearchQueueClient searchQueueClient;
    private IUnitOfWork unitOfWork;
    private ILanguageDescriptionMapper languageDescriptionMapper;
    private IList<DomainModels.Glossary> glossaries;
    private DomainModels.Glossary glossary;
    private GlossaryDetail glossaryDetail;
    private GlossaryCreate glossaryCreate;
    private GlossaryUpdate glossaryUpdate;
    private const string CurrentEmail = "Its@me.ch";

    [SetUp]
    public void SetUp()
    {
        mapper = Substitute.For<IMapper>();
        glossaryRepository = Substitute.For<IGlossaryRepository>();
        entryRepository = Substitute.For<IEntryRepository>();
        identityService = Substitute.For<IIdentityService>();
        authorizationService = Substitute.For<IAuthorizationService>();
        searchQueueClient = Substitute.For<ISearchQueueClient>();
        unitOfWork = Substitute.For<IUnitOfWork>();
        languageDescriptionMapper = Substitute.For<ILanguageDescriptionMapper>();

        glossaries = new List<DomainModels.Glossary>
        {
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 1,
                Code = "123",
                Description = "Description",
            },
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 2,
                Code = "abc",
                Description = "Description 2",
            }
        };

        glossaryCreate = new()
        {
            Code = "123",
            DescriptionDe = "de",
            DescriptionEn = "en",
            DescriptionFr = "fr",
            DescriptionIt = "it",
            DescriptionRm = "rm",
            Description = "description",
        };

        glossaryUpdate = new()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Code = "123",
            DescriptionDe = "de",
            DescriptionEn = "en",
            DescriptionFr = "fr",
            DescriptionIt = "it",
            DescriptionRm = "rm",
            Description = "description",
        };

        glossary = new()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Code = glossaryCreate.Code,
            Description = glossaryCreate.Description,
            Entries = new List<DomainModels.Entry>
            {
                new() { CreatedBy = null, ModifiedBy = null, Id = 10 },
                new() { CreatedBy = null, ModifiedBy = null, Id = 11 }
            }
        };

        glossaryDetail = new()
        {
            Id = glossary.Id,
            Code = glossary.Code,
            CreatedBy = CurrentEmail,
            Description = glossary.Description,
            EntryCount = 0,
            Name = "de"
        };

        identityService.GetCurrentEmail().ReturnsForAnyArgs(CurrentEmail);
        mapper.Map<DomainModels.Glossary>(glossaryCreate).Returns(glossary);
        languageDescriptionMapper.Map<DomainModels.GlossaryTranslation>(glossaryCreate).Returns(Array.Empty<DomainModels.GlossaryTranslation>());
        glossaryRepository.GetById(1).Returns(glossary);
        mapper.Map<GlossaryDetail>(glossary).Returns(glossaryDetail);
        mapper.Map<GlossaryUpdate>(glossary).Returns(glossaryUpdate);

        identityService.GetCurrentEmail().ReturnsForAnyArgs(CurrentEmail);

        glossaryService = new GlossaryService(
            glossaryRepository,
            entryRepository,
            identityService,
            searchQueueClient,
            unitOfWork,
            languageDescriptionMapper,
            mapper,
            authorizationService,
            Substitute.For<ILogger<GlossaryService>>()
        );
    }

    [TearDown]
    public void TearDown()
    {
        glossaryRepository.ClearSubstitute();
        entryRepository.ClearSubstitute();
        identityService.ClearSubstitute();
        searchQueueClient.ClearSubstitute();
        unitOfWork.ClearSubstitute();
        languageDescriptionMapper.ClearSubstitute();
        authorizationService.ClearSubstitute();
        mapper.ClearSubstitute();
    }

    [Test]
    public async Task GetAllDetails_WhenCalled_ShouldReturnGlossaryDetails()
    {
        var glossaryWithEntryCount = glossaries.Select(g => new GlossaryWithEntryCount
        {
            Glossary = g,
            EntryCount = g.Id == 1 ? 12 : 0
        });
        glossaryRepository.GetAllDetails().Returns(glossaryWithEntryCount);
        var glossaryDetails = new List<GlossaryDetail> {
            new()
            {
                CreatedBy = null,
                Code = glossaries.First().Code,
                Description = glossaries.First().Description,
                EntryCount = 12
            },
            new()
            {
                CreatedBy = null,
                Code = glossaries.Last().Code,
                Description = glossaries.Last().Description,
                EntryCount = 0
            }
        };
        mapper.Map<IEnumerable<GlossaryDetail>>(glossaryWithEntryCount).Returns(glossaryDetails);

        var result = (await glossaryService.GetAllDetails()).ToList();
        Assert.That(result, Is.EqualTo(glossaryDetails));
    }

    [Test]
    public async Task GetAll_WhenCalled_ReturnsAllGlossaries()
    {
        glossaryRepository.GetAll().Returns(glossaries);
        var mappedGlossaries = new List<GlossarySummary>();
        mapper.Map<IEnumerable<GlossarySummary>>(glossaries).Returns(mappedGlossaries);

        var result = await glossaryService.GetAll();

        Assert.That(result, Is.SameAs(mappedGlossaries));
    }

    [Test]
    public async Task Create_WithValidData_ShouldReturnGlossaryDetail()
    {
        var result = await glossaryService.Create(glossaryCreate);
        await languageDescriptionMapper.Received().Map<DomainModels.GlossaryTranslation>(glossaryCreate);
        await glossaryRepository.Received().Create(glossary);
        await unitOfWork.Received().SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(glossaryDetail));
            Assert.That(glossary.ModifiedBy, Is.EqualTo(CurrentEmail));
            Assert.That(glossary.CreatedBy, Is.EqualTo(CurrentEmail));
        }
    }

    [Test]
    public async Task Update_WhenGlossaryNotFound_ShouldThrowEntityNotFoundException()
    {
        glossaryRepository.GetById(glossaryUpdate.Id).Returns(Task.FromResult<DomainModels.Glossary>(null));
        await unitOfWork.DidNotReceive().SaveChangesAsync();
        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await glossaryService.Update(glossaryUpdate));
    }

    [Test]
    public async Task Update_WithValidData_ShouldReturnGlossaryDetail()
    {
        mapper.Map<DomainModels.Glossary>(glossaryUpdate).Returns(glossary);
        mapper.Map<GlossaryDetail>(glossary).Returns(glossaryDetail);

        var result = await glossaryService.Update(glossaryUpdate);

        await languageDescriptionMapper.Received().Map<DomainModels.GlossaryTranslation>(glossaryUpdate);
        glossaryRepository.Received().Update(glossary, glossary);
        await unitOfWork.Received().SaveChangesAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(glossaryDetail));
            Assert.That(glossary.ModifiedBy, Is.EqualTo(CurrentEmail));
        }
    }

    [Test]
    public async Task GetDetail_WhenGlossaryNotFound_ShouldThrowEntityNotFoundException()
    {
        glossaryRepository.GetById(0).Returns(Task.FromResult<DomainModels.Glossary>(null));
        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await glossaryService.GetDetail(0));

        await glossaryRepository.Received().GetById(0);
    }

    [Test]
    public async Task GetDetail_WhenGlossaryExists_ShouldReturnGlossaryUpdate()
    {
        var result = await glossaryService.GetDetail(1);

        Assert.That(result, Is.EqualTo(glossaryUpdate));

        await glossaryRepository.Received().GetById(1);
    }

    [Test]
    public async Task GetAllForModification_ForWriter_ReturnsOnlyAuthorized()
    {
        var authorizedIds = new[] { 1, 2 };
        authorizationService.IsWriter().Returns(true);
        authorizationService.GetAuthorizedGlossaryIds().Returns(authorizedIds);
        glossaryRepository.GetAuthorizedByIds(Arg.Any<IEnumerable<int>>()).Returns(glossaries);

        var mappedGlossaries = new List<GlossarySummary>();
        mapper.Map<IEnumerable<GlossarySummary>>(glossaries).Returns(mappedGlossaries);

        var result = await glossaryService.GetAllForModification();
        Assert.That(result, Is.SameAs(mappedGlossaries));

        authorizationService.Received(1).GetAuthorizedGlossaryIds();
        await glossaryRepository.Received(1).GetAuthorizedByIds(authorizedIds);
    }

    [Test]
    public async Task GetAllForModification_ForNonWriter_ReturnsAllGlossaries()
    {
        authorizationService.IsWriter().Returns(false);
        glossaryRepository.GetAll().Returns(glossaries);

        var mappedGlossaries = new List<GlossarySummary>();
        mapper.Map<IEnumerable<GlossarySummary>>(glossaries).Returns(mappedGlossaries);

        var result = await glossaryService.GetAllForModification();
        Assert.That(result, Is.SameAs(mappedGlossaries));

        authorizationService.Received(0).GetAuthorizedGlossaryIds();
        await glossaryRepository.Received(0).GetAuthorizedByIds(Arg.Any<IEnumerable<int>>());
    }
}
