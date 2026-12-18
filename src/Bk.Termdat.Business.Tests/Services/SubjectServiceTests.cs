using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Domain;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Domain.Projections;
using Bk.Termdat.Business.Mapping;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Exceptions;
using Bogus;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class SubjectServiceTests
{
    private SubjectService subjectService;
    private readonly ISubjectRepository subjectRepository = Substitute.For<ISubjectRepository>();
    private readonly IDomainRepository domainRepository = Substitute.For<IDomainRepository>();
    private readonly IMapper mapper = Substitute.For<IMapper>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ILanguageDescriptionMapper languageDescriptionMapper = Substitute.For<ILanguageDescriptionMapper>();
    private readonly IIdentityService identityService = Substitute.For<IIdentityService>();
    private readonly ILogger<SubjectService> logger = Substitute.For<ILogger<SubjectService>>();
    private readonly IDomainService domainService = Substitute.For<IDomainService>();

    private IEnumerable<Subject> subjects;
    private IEnumerable<DomainWithEntryCount> domains;
    private IEnumerable<SubjectWithEntryCount> subjectWithEntryCoutns;
    private readonly string currentEmail = "me@me.com";
    private SubjectModification subjectModification;
    private SubjectDetail subjectDetail;

    [SetUp]
    public void SetUp()
    {
        subjectRepository.ClearSubstitute();
        mapper.ClearSubstitute();

        subjects = new List<Subject>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1 },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2 },
            new() { CreatedBy = null, ModifiedBy = null, Id = 3 },
        };
        subjectModification = new SubjectModification
        {
            Id = 1,
            DescriptionDe = "New Subject De",
            DescriptionEn = "New Subject En",
            DescriptionFr = "New Subject Fr",
            DescriptionIt = "New Subject It",
            DescriptionRm = "New Subject Rm",
            Domains = new List<DomainModification>()
        };
        domains = new List<Domain.Models.Domain>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, SubjectId = 1 },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, SubjectId = 1 },
            new() { CreatedBy = null, ModifiedBy = null, Id = 3, SubjectId = 1 },
            new() { CreatedBy = null, ModifiedBy = null, Id = 4, SubjectId = 2 },
            new() { CreatedBy = null, ModifiedBy = null, Id = 5, SubjectId = 2 }
        }.Select(d => new DomainWithEntryCount { Domain = d, EntryCount = d.Id - 1 });

        subjectWithEntryCoutns = subjects.Select(s => new SubjectWithEntryCount { Subject = s, EntryCount = s.Id - 1 });
        subjectDetail = new Faker<SubjectDetail>().Generate();

        subjectRepository.GetAll().Returns(subjects);
        subjectRepository.GetAllDetails().Returns(subjectWithEntryCoutns);
        subjectRepository.GetById(subjects.First().Id).Returns(subjects.First());

        domainRepository.GetAllDetails().Returns(domains);

        identityService.GetCurrentEmail().Returns(currentEmail);
        mapper.Map<SubjectModification>(subjects.First()).Returns(subjectModification);
        mapper.Map<Subject>(subjectModification).Returns(subjects.First());
        mapper.Map<SubjectDetail>(Arg.Any<Subject>()).Returns(subjectDetail);
        unitOfWork
            .When(uow => uow.ExecuteInTransactionAsync(Arg.Any<Func<Task>>()))
            .Do(async x => await x.Arg<Func<Task>>()());

        subjectService = new SubjectService(
            subjectRepository,
            domainRepository,
            domainService,
            identityService,
            unitOfWork,
            mapper,
            languageDescriptionMapper,
            logger);
    }

    [TearDown]
    public void TearDown()
    {
        subjectRepository.ClearSubstitute();
        domainRepository.ClearSubstitute();
        mapper.ClearSubstitute();
        unitOfWork.ClearSubstitute();
        languageDescriptionMapper.ClearSubstitute();
        identityService.ClearSubstitute();
        logger.ClearSubstitute();
        domainService.ClearSubstitute();
    }

    [Test]
    public async Task Update_WhenSubjectNotFound_ThrowsEntityNotFoundException()
    {
        subjectRepository.GetById(1).Returns(null as Subject);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => subjectService.Update(subjectModification));
    }

    private static readonly TestCaseData[] invalidUpdateCases =
    [
        new TestCaseData((SubjectModification)null).SetArgDisplayNames("null"),
        new TestCaseData(new SubjectModification
        {
            Id = null,
            DescriptionDe = "de",
            DescriptionEn = "en",
            DescriptionFr = "fr",
            DescriptionIt = "it",
            DescriptionRm = "rm",
            Domains = [],
        }).SetArgDisplayNames("Id=null"),
    ];

    [TestCaseSource(nameof(invalidUpdateCases))]
    public async Task Update_WithInvalidSubject_ThrowsArgumentException(SubjectModification modification)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => subjectService.Update(modification));
    }

    [Test]
    public async Task Update_WithValidModification_ReturnsSubjectDetail()
    {
        var result = await subjectService.Update(subjectModification);

        Assert.That(subjectModification, Is.Not.Null);
        Assert.That(subjectModification.Id, Is.Not.Null);
        await subjectRepository.Received(2).GetById(subjectModification.Id.Value);
        mapper.Received(1).Map<Subject>(subjectModification);
        identityService.Received().GetCurrentEmail();
        await languageDescriptionMapper.Received(1).Map<SubjectTranslation>(subjectModification);
        subjectRepository.Received(1).Update(subjects.First(), subjects.First());
        await unitOfWork.Received(1).SaveChangesAsync();

        Assert.That(result, Is.EqualTo(subjectDetail));
    }

    [Test]
    public async Task Update_WithDomains_UpdatesExistingAndCreatesNewDomains()
    {
        subjectModification.Domains = new List<DomainModification>()
        {
            new()
            {
                Id = 1,
                DescriptionDe = " De",
                DescriptionEn = "En",
                DescriptionFr = "Fr",
                DescriptionIt = "It",
                DescriptionRm = "Rm"
            },
            new()
            {
                DescriptionDe = " De",
                DescriptionEn = "En",
                DescriptionFr = "Fr",
                DescriptionIt = "It",
                DescriptionRm = "Rm"
            }
        };
        var result = await subjectService.Update(subjectModification);

        await domainService.Received(1).Update(subjectModification.Domains.First());
        await domainService.Received(1).Create(subjectModification.Domains.Last());
        await unitOfWork.Received(1).SaveChangesAsync();

        Assert.That(result, Is.EqualTo(subjectDetail));
    }

    [Test]
    public async Task GetDetail_WhenNotFound_ThrowsEntityNotFoundException()
    {
        subjectRepository.GetById(20).Returns(null as Subject);
        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await subjectService.GetDetail(20));
    }

    [Test]
    public async Task GetDetail_ForExistingId_ReturnsSubjectModification()
    {
        var result = await subjectService.GetDetail(1);
        await subjectRepository.Received().GetById(1);
        mapper.Received().Map<SubjectModification>(subjects.First());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.EqualTo(subjectModification));
        }
    }

    [Test]
    public async Task Create_WithValidModification_ReturnsSubjectDetail()
    {
        var subjectCreate = new SubjectModification
        {
            DescriptionDe = "New Subject De",
            DescriptionEn = "New Subject En",
            DescriptionFr = "New Subject Fr",
            DescriptionIt = "New Subject It",
            DescriptionRm = "New Subject Rm",
            Domains = new List<DomainModification>()
        };

        var result = await subjectService.Create(subjectCreate);

        await languageDescriptionMapper.Received(1).Map<SubjectTranslation>(subjectCreate);
        await subjectRepository.Received(1).Create(Arg.Any<Subject>());
        await unitOfWork.Received().SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.EqualTo(subjectDetail));
        }
    }

    [Test]
    public async Task Create_WithDomains_CreatesDomains()
    {
        subjectModification.Domains = new List<DomainModification>()
        {
            new()
            {
                DescriptionDe = " De",
                DescriptionEn = "En",
                DescriptionFr = "Fr",
                DescriptionIt = "It",
                DescriptionRm = "Rm"
            }
        };
        var result = await subjectService.Create(subjectModification);

        await domainService.Received(1).Create(subjectModification.Domains.First());
        await unitOfWork.Received(1).SaveChangesAsync();

        Assert.That(result, Is.EqualTo(subjectDetail));
    }

    [Test]
    public async Task GetAll_WhenCalled_ReturnsMappedSubjects()
    {
        var mappedSubjects = new List<SubjectSummary>();
        mapper.Map<IEnumerable<SubjectSummary>>(subjects).Returns(mappedSubjects);

        var result = await subjectService.GetAll();

        Assert.That(result, Is.SameAs(mappedSubjects));
    }

    [Test]
    public async Task GetAllDetails_WhenCalled_ReturnsDetailsWithDomains()
    {
        var mappedSubjects = new List<SubjectDetail>
        {
            new(){ CreatedBy = null, Domains = null, ModifiedBy = null,Id = 1},
            new(){ CreatedBy = null, Domains = null, ModifiedBy = null,Id = 2},
            new(){ CreatedBy = null, Domains = null, ModifiedBy = null,Id = 3}
        };
        mapper.Map<IEnumerable<SubjectDetail>>(subjectWithEntryCoutns).Returns(mappedSubjects);

        var domains1 = new List<DomainDetail>
        {
            new() { CreatedBy = null, ModifiedBy = null,Id = 1, SubjectId = 1, Name = "Domain 1"},
            new() { CreatedBy = null, ModifiedBy = null,Id =2, SubjectId = 1, Name = "Domain 2"},
            new() { CreatedBy = null, ModifiedBy = null,Id = 3, SubjectId = 1, Name = "Domain 3"}
        };
        var empty = Array.Empty<DomainDetail>();
        mapper.Map<IEnumerable<DomainDetail>>(Arg.Any<object>()).Returns(domains1, empty);

        var result = await subjectService.GetAllDetails();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EquivalentTo(mappedSubjects));
            Assert.That(mappedSubjects.First().Domains, Is.EqualTo(domains1));
            Assert.That(mappedSubjects.Skip(1).First().Domains, Is.Empty);
        }
    }

    [Test]
    public async Task Delete_WhenSubjectHasNoEntries_DeletesSubject()
    {
        subjectRepository.GetEntryCountById(subjects.First().Id).Returns(0);

        await subjectService.Delete(subjects.First().Id);

        subjectRepository.Received(1).Delete(Arg.Is(subjects.First()));
        await unitOfWork.Received(1).SaveChangesAsync();
    }

    [Test]
    public async Task Delete_WhenSubjectIsNull_ThrowsEntityNotFoundException()
    {
        subjectRepository.GetById(Arg.Any<int>()).Returns(null as Subject);

        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await subjectService.Delete(subjects.First().Id));
        subjectRepository.DidNotReceive().Delete(Arg.Any<Subject>());
        await unitOfWork.DidNotReceive().SaveChangesAsync();
    }

    [Test]
    public async Task Delete_WhenSubjectHasEntries_ThrowsBusinessValidationException()
    {
        subjectRepository.GetEntryCountById(subjects.First().Id).Returns(1);

        await Assert.ThrowsAsync<BusinessValidationException>(async () => await subjectService.Delete(subjects.First().Id));
        subjectRepository.DidNotReceive().Delete(Arg.Any<Subject>());
        await unitOfWork.DidNotReceive().SaveChangesAsync();
    }
}
