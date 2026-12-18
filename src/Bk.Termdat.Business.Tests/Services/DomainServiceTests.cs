using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Domain;
using Bk.Termdat.Business.Mapping;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Exceptions;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;
using DomainModels = Bk.Termdat.Business.Domain.Models;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class DomainServiceTests
{
    private DomainService domainService;
    private IDomainRepository domainRepository;
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IMapper mapper = Substitute.For<IMapper>();
    private readonly ILanguageDescriptionMapper languageDescriptionMapper = Substitute.For<ILanguageDescriptionMapper>();
    private readonly IIdentityService identityService = Substitute.For<IIdentityService>();
    private const string CurrentEmail = "Its@me.ch";
    private DomainModels.Domain domain;
    private DomainModification domainModification;
    private DomainDetail domainDetail;
    private IEnumerable<DomainModels.Domain> domains;
    private IEnumerable<DomainModification> domainModifications;

    [SetUp]
    public void SetUp()
    {
        domainModification = new()
        {
            Id = 1,
            DescriptionDe = "de",
            DescriptionEn = "en",
            DescriptionFr = "fr",
            DescriptionIt = "it",
            DescriptionRm = "rm",
            SubjectId = 2
        };
        domainDetail = new()
        {
            Id = 1,
            SubjectId = 2,
            Name = "name",
            ModifiedBy = CurrentEmail,
            CreatedBy = CurrentEmail
        };
        domain = new()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            SubjectId = 2,
            Entries = Array.Empty<DomainModels.Entry>()
        };
        domains = new List<DomainModels.Domain>
        {
            domain,
            new () {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 2,
                SubjectId = 2,
                Entries = Array.Empty<DomainModels.Entry>()
            }
        };
        domainModifications = new List<DomainModification>{
            domainModification, new ()
            {
                Id = 2,
                SubjectId = 2,
                DescriptionDe = "de",
                DescriptionFr = "fr",
                DescriptionIt = "it",
                DescriptionRm = "rm",
                DescriptionEn = "en"
            }
        };

        domainRepository = Substitute.For<IDomainRepository>();
        domainRepository.GetById(1).Returns(domain);
        domainRepository.GetAll().Returns(domains);
        identityService.GetCurrentEmail().ReturnsForAnyArgs(CurrentEmail);
        mapper.Map<DomainModels.Domain>(domainModification).Returns(domain);
        mapper.Map<DomainDetail>(domain).Returns(domainDetail);
        mapper.Map<IEnumerable<DomainModification>>(domains).Returns(domainModifications);

        domainService = new DomainService(domainRepository, unitOfWork, mapper, identityService, languageDescriptionMapper);
    }

    [TearDown]
    public void TearDown()
    {
        mapper.ClearSubstitute();
        domainRepository.ClearSubstitute();
        unitOfWork.ClearSubstitute();
    }

    [Test]
    public async Task GetAllDescriptions_WhenCalled_ReturnsAllDescriptions()
    {
        var result = await domainService.GetAllDescriptions();

        await domainRepository.Received(1).GetAll();
        mapper.Received(1).Map<IEnumerable<DomainModification>>(domains);
        Assert.That(result, Is.EqualTo(domainModifications));
    }

    [Test]
    public async Task Create_WithNullModification_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await domainService.Create(null));
    }

    [Test]
    public async Task Create_WithValidModification_ReturnsDomainDetail()
    {
        var result = await domainService.Create(domainModification);

        mapper.Received().Map<DomainModels.Domain>(domainModification);
        await languageDescriptionMapper.Received().Map<DomainModels.DomainTranslation>(domainModification);
        await domainRepository.Received().Create(domain);
        await unitOfWork.Received().SaveChangesAsync();
        await domainRepository.GetById(domain.Id);
        mapper.Received().Map<DomainDetail>(domain);

        Assert.That(result, Is.EqualTo(domainDetail));
    }

    [Test]
    public async Task Update_WhenDomainNotFound_ThrowsEntityNotFoundException()
    {
        domainRepository.GetById(1).Returns(null as DomainModels.Domain);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => domainService.Update(domainModification));
    }

    private static readonly TestCaseData[] invalidUpdateCases =
    [
        new TestCaseData(null, typeof(ArgumentNullException)).SetArgDisplayNames("null"),
        new TestCaseData(
            new DomainModification
            {
                Id = null,
                DescriptionDe = "de",
                DescriptionEn = "en",
                DescriptionFr = "fr",
                DescriptionIt = "it",
                DescriptionRm = "rm",
            },
            typeof(ArgumentException)).SetArgDisplayNames("Id=null"),
    ];

    [TestCaseSource(nameof(invalidUpdateCases))]
    public async Task Update_WithInvalidInput_ThrowsExpectedException(DomainModification modification, Type expectedExceptionType)
    {
        await Assert.ThrowsAsync(expectedExceptionType, () => domainService.Update(modification));
    }

    [Test]
    public async Task Update_WithValidModification_ReturnsDomainDetail()
    {
        var result = await domainService.Update(domainModification);

        domainRepository.Received().Update(domain, domain);
        await unitOfWork.Received().SaveChangesAsync();
        await domainRepository.Received().GetById(domain.Id);
        mapper.Received().Map<DomainDetail>(domain);

        Assert.That(result, Is.EqualTo(domainDetail));
    }

    [Test]
    public async Task Delete_DomainWithoutEntries_DeletesDomain()
    {
        domainRepository.GetEntryCountById(1).Returns(0);

        await domainService.Delete(domain.Id);

        domainRepository.Received(1).Delete(Arg.Is(domain));
        await unitOfWork.Received(1).SaveChangesAsync();
    }

    [Test]
    public async Task Delete_WhenDomainNotFound_ThrowsEntityNotFoundException()
    {
        domainRepository.GetById(Arg.Any<int>()).Returns(null as DomainModels.Domain);

        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await domainService.Delete(domain.Id));
        domainRepository.DidNotReceive().Delete(Arg.Any<DomainModels.Domain>());
        await unitOfWork.DidNotReceive().SaveChangesAsync();
    }

    [Test]
    public async Task Delete_WhenDomainHasEntries_ThrowsBusinessValidationException()
    {
        domainRepository.GetEntryCountById(domain.Id).Returns(1);

        await Assert.ThrowsAsync<BusinessValidationException>(async () => await domainService.Delete(domain.Id));
        domainRepository.DidNotReceive().Delete(Arg.Any<DomainModels.Domain>());
        await unitOfWork.DidNotReceive().SaveChangesAsync();
    }
}
